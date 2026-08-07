using System.Security.Claims;
using System.Text;
using InterSanCarlos.Application.Features.Authentication.Interfaces;
using InterSanCarlos.Application.Features.Authentication.Models;
using InterSanCarlos.Domain.Entities.People;
using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Domain.Enums;
using InterSanCarlos.Infrastructure.Email;
using InterSanCarlos.Infrastructure.Identity;
using InterSanCarlos.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using AuthenticationServiceContract =
    InterSanCarlos.Application.Features.Authentication.Interfaces
        .IAuthenticationService;

namespace InterSanCarlos.Infrastructure.Authentication;

public sealed class AuthenticationService : AuthenticationServiceContract
{
    private const string DeviceFingerprintHeader = "X-Device-Fingerprint";
    private const string CorrelationIdHeader = "X-Correlation-ID";

    private readonly InterSanCarlosDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationSessionService _applicationSessionService;
    private readonly LocalRegistrationOptions _localRegistrationOptions;
    private readonly ExternalAuthenticationOptions _externalAuthenticationOptions;
    private readonly MfaPolicyOptions _mfaOptions;
    private readonly IAccountEmailSender _emailSender;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<AuthenticationService> _logger;

    public AuthenticationService(
        InterSanCarlosDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationSessionService applicationSessionService,
        IOptions<LocalRegistrationOptions> localRegistrationOptions,
        IOptions<ExternalAuthenticationOptions> externalAuthenticationOptions,
        IOptions<MfaPolicyOptions> mfaOptions,
        IAccountEmailSender emailSender,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuthenticationService> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _signInManager = signInManager;
        _applicationSessionService = applicationSessionService;
        _localRegistrationOptions = localRegistrationOptions.Value;
        _externalAuthenticationOptions = externalAuthenticationOptions.Value;
        _mfaOptions = mfaOptions.Value;
        _emailSender = emailSender;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task<AuthenticationResult<LoginResponse>> LoginAsync(
        LoginRequest request,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var normalizedEmail = _userManager.NormalizeEmail(email);

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .Include(currentUser => currentUser.Person)
            .SingleOrDefaultAsync(
                currentUser => currentUser.NormalizedEmail == normalizedEmail,
                cancellationToken);

        if (user is null)
        {
            await RecordAuthenticationEventAsync(
                null,
                AuthenticationEventType.LoginFailed,
                false,
                "Credenciales inválidas.",
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<LoginResponse>.Failure(
                AuthenticationOutcome.InvalidCredentials,
                "Correo o contraseña incorrectos.");
        }

        if (!user.IsActive ||
            !user.Person.IsActive ||
            user.Person.IsDeleted)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.LoginFailed,
                false,
                "Usuario o persona inactiva.",
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<LoginResponse>.Failure(
                AuthenticationOutcome.Inactive,
                "La cuenta no está disponible.");
        }

        var signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.AccountLocked,
                false,
                "Cuenta bloqueada por intentos fallidos.",
                clientContext,
                100,
                cancellationToken);

            return AuthenticationResult<LoginResponse>.Failure(
                AuthenticationOutcome.LockedOut,
                "La cuenta está temporalmente bloqueada.");
        }

        if (signInResult.IsNotAllowed)
        {
            var failureMessage = user.EmailConfirmed
                ? "El inicio de sesion no esta permitido."
                : "Debes confirmar tu correo antes de iniciar sesion.";

            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.LoginFailed,
                false,
                !user.EmailConfirmed
                    ? "Correo pendiente de verificacion."
                    : "Inicio de sesion no permitido por Identity.",
                clientContext,
                25,
                cancellationToken);

            return AuthenticationResult<LoginResponse>.Failure(
                user.EmailConfirmed
                    ? AuthenticationOutcome.NotAllowed
                    : AuthenticationOutcome.EmailNotConfirmed,
                failureMessage);
        }

        if (!signInResult.Succeeded && !signInResult.RequiresTwoFactor)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.LoginFailed,
                false,
                "Credenciales inválidas.",
                clientContext,
                25,
                cancellationToken);

            return AuthenticationResult<LoginResponse>.Failure(
                AuthenticationOutcome.InvalidCredentials,
                "Correo o contraseña incorrectos.");
        }

        var deviceFingerprintHash = SessionTokenService.HashOptional(
            clientContext.DeviceFingerprint);
        var userAgentHash = SessionTokenService.HashOptional(
            clientContext.UserAgent);
        var ipAddressMasked = ClientSecurityData.MaskIpAddress(
            clientContext.IpAddress);

        var risk = await EvaluateRiskAsync(
            user.Id,
            deviceFingerprintHash,
            userAgentHash,
            ipAddressMasked,
            cancellationToken);

        var roles = await _userManager.GetRolesAsync(user);
        var isPrivileged = MfaAccessPolicy.IsPrivileged(
            roles,
            _mfaOptions);

        if (isPrivileged && !user.TwoFactorEnabled)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.LoginFailed,
                false,
                "Cuenta privilegiada sin MFA activa.",
                clientContext,
                Math.Max(75, risk.Score),
                cancellationToken);

            _logger.LogWarning(
                "SECURITY_ALERT PrivilegedLoginBlockedWithoutMfa UserId={UserId} Roles={Roles}.",
                user.Id,
                string.Join(",", roles));

            return AuthenticationResult<LoginResponse>.Failure(
                AuthenticationOutcome.MfaEnrollmentRequired,
                "La cuenta privilegiada requiere MFA activa antes de iniciar sesion.");
        }

        if (MfaAccessPolicy.RequiresChallenge(
                user.TwoFactorEnabled,
                isPrivileged,
                risk.Level,
                _mfaOptions))
        {
            var challenge = await CreateMfaChallengeAsync(
                user,
                request.RememberMe,
                request.DeviceName,
                clientContext,
                risk.Score,
                risk.Level,
                cancellationToken);

            return new AuthenticationResult<LoginResponse>(
                AuthenticationOutcome.RequiresTwoFactor,
                new LoginResponse(null, challenge),
                "Se requiere un segundo factor de autenticacion.");
        }

        var currentUser = await _applicationSessionService.SignInAsync(
            user,
            request.RememberMe,
            request.DeviceName,
            clientContext,
            AuthenticationEventType.LoginSucceeded,
            cancellationToken);

        return AuthenticationResult<LoginResponse>.Success(
            new LoginResponse(currentUser));
    }

    public async Task<AuthenticationResult<LoginResponse>>
        VerifyMfaChallengeAsync(
            VerifyMfaChallengeRequest request,
            LoginClientContext clientContext,
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var challengeKeyHash = SessionTokenService.Hash(
            request.ChallengeToken.Trim());
        var now = DateTimeOffset.UtcNow;
        var challenge = await _dbContext.MfaChallenges
            .SingleOrDefaultAsync(
                current => current.ChallengeKeyHash == challengeKeyHash,
                cancellationToken);

        if (challenge is null ||
            challenge.ConsumedAtUtc.HasValue ||
            challenge.RevokedAtUtc.HasValue ||
            challenge.ExpiresAtUtc <= now ||
            challenge.FailedAttempts >= challenge.MaximumAttempts)
        {
            return AuthenticationResult<LoginResponse>.Failure(
                AuthenticationOutcome.MfaChallengeInvalid,
                "El desafio MFA no es valido o ya expiro.");
        }

        var currentFingerprintHash = SessionTokenService.HashOptional(
            clientContext.DeviceFingerprint);
        var currentUserAgentHash = SessionTokenService.HashOptional(
            clientContext.UserAgent);
        var contextMatches =
            (challenge.DeviceFingerprintHash is null ||
             string.Equals(
                 challenge.DeviceFingerprintHash,
                 currentFingerprintHash,
                 StringComparison.Ordinal)) &&
            (challenge.UserAgentHash is null ||
             string.Equals(
                 challenge.UserAgentHash,
                 currentUserAgentHash,
                 StringComparison.Ordinal));

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .Include(currentUser => currentUser.Person)
            .SingleOrDefaultAsync(
                currentUser => currentUser.Id == challenge.UserId,
                cancellationToken);

        if (!contextMatches ||
            user is null ||
            !user.IsActive ||
            !user.Person.IsActive ||
            user.Person.IsDeleted ||
            !user.TwoFactorEnabled)
        {
            challenge.FailedAttempts++;

            if (challenge.FailedAttempts >= challenge.MaximumAttempts)
            {
                challenge.RevokedAtUtc = now;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            await RecordAuthenticationEventAsync(
                challenge.UserId,
                AuthenticationEventType.MfaChallenge,
                false,
                "Desafio MFA rechazado por contexto o cuenta invalida.",
                clientContext,
                Math.Max(75, challenge.RiskScore),
                cancellationToken);

            return AuthenticationResult<LoginResponse>.Failure(
                AuthenticationOutcome.MfaChallengeInvalid,
                "El desafio MFA no es valido o ya expiro.");
        }

        var normalizedMethod = request.Method.Trim().ToLowerInvariant();
        var valid = normalizedMethod switch
        {
            "recovery" =>
                (await _userManager.RedeemTwoFactorRecoveryCodeAsync(
                    user,
                    request.Code.Trim())).Succeeded,
            "authenticator" =>
                await _userManager.VerifyTwoFactorTokenAsync(
                    user,
                    TokenOptions.DefaultAuthenticatorProvider,
                    NormalizeAuthenticatorCode(request.Code)),
            _ => false
        };

        if (!valid)
        {
            challenge.FailedAttempts++;

            if (challenge.FailedAttempts >= challenge.MaximumAttempts)
            {
                challenge.RevokedAtUtc = now;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.MfaChallenge,
                false,
                "Codigo MFA invalido.",
                clientContext,
                challenge.RiskScore,
                cancellationToken);

            return AuthenticationResult<LoginResponse>.Failure(
                AuthenticationOutcome.MfaChallengeInvalid,
                "El codigo MFA no es valido.");
        }

        challenge.ConsumedAtUtc = now;

        _dbContext.AuthenticationEvents.Add(new AuthenticationEvent
        {
            UserId = user.Id,
            EventType = normalizedMethod == "recovery"
                ? AuthenticationEventType.RecoveryCodeUsed
                : AuthenticationEventType.MfaChallenge,
            WasSuccessful = true,
            IpAddressMasked = ClientSecurityData.MaskIpAddress(
                clientContext.IpAddress),
            DeviceFingerprintHash = currentFingerprintHash,
            RiskScore = challenge.RiskScore,
            CorrelationId = clientContext.CorrelationId,
            OccurredAtUtc = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        var currentUser = await _applicationSessionService.SignInAsync(
            user,
            challenge.RememberMe,
            challenge.DeviceName,
            clientContext,
            AuthenticationEventType.LoginSucceeded,
            cancellationToken);

        return AuthenticationResult<LoginResponse>.Success(
            new LoginResponse(currentUser));
    }

    public async Task<AuthenticationResult<RegistrationResponse>> RegisterAsync(
        RegisterRequest request,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = NormalizeRequired(request.Email);
        var normalizedEmail = _userManager.NormalizeEmail(email);
        var identification = NormalizeRequired(request.Identification);
        var identificationNormalized =
            NormalizeIdentification(identification);

        var existingUser = await _dbContext.Users
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                currentUser => currentUser.NormalizedEmail == normalizedEmail,
                cancellationToken);

        if (existingUser is not null)
        {
            await RecordAuthenticationEventAsync(
                existingUser.Id,
                AuthenticationEventType.RegistrationFailed,
                false,
                "Ya existe una cuenta con el correo indicado.",
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<RegistrationResponse>.Failure(
                AuthenticationOutcome.EmailAlreadyInUse,
                "Ya existe una cuenta registrada con ese correo.");
        }

        var identificationInUse = await _dbContext.People
            .IgnoreQueryFilters()
            .AnyAsync(
                person =>
                    person.IdentificationNormalized ==
                        identificationNormalized &&
                    !person.IsDeleted,
                cancellationToken);

        if (identificationInUse)
        {
            await RecordAuthenticationEventAsync(
                null,
                AuthenticationEventType.RegistrationFailed,
                false,
                "La identificacion ya pertenece a otra persona.",
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<RegistrationResponse>.Failure(
                AuthenticationOutcome.IdentificationAlreadyInUse,
                "La identificacion ya esta registrada.");
        }

        var now = DateTimeOffset.UtcNow;
        var roleName = string.IsNullOrWhiteSpace(
                _localRegistrationOptions.DefaultPublicRole)
            ? SystemRoles.Fan
            : _localRegistrationOptions.DefaultPublicRole.Trim();

        var person = new Person
        {
            PersonId = Guid.NewGuid(),
            FirstName = NormalizeRequired(request.FirstName),
            LastName1 = NormalizeRequired(request.LastName1),
            LastName2 = NormalizeOptional(request.LastName2),
            Identification = identification,
            IdentificationNormalized = identificationNormalized,
            BirthDate = request.BirthDate,
            Email = email,
            Phone = NormalizeRequired(request.Phone),
            Nationality = NormalizeRequired(request.Nationality),
            Address = NormalizeRequired(request.Address),
            IsActive = true,
            IsDeleted = false,
            CreatedAtUtc = now
        };

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            PersonId = person.PersonId,
            Person = person,
            UserName = email,
            Email = email,
            EmailConfirmed = false,
            IsActive = true,
            LockoutEnabled = true,
            CreatedAtUtc = now
        };

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            _dbContext.People.Add(person);
            await _dbContext.SaveChangesAsync(cancellationToken);

            var createResult = await _userManager.CreateAsync(
                user,
                request.Password);

            if (!createResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);

                return await BuildRegistrationFailureAsync(
                    createResult,
                    clientContext,
                    cancellationToken);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user,
                roleName);

            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);

                return await BuildRegistrationFailureAsync(
                    roleResult,
                    clientContext,
                    cancellationToken);
            }

            var confirmationCode =
                await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var confirmationUrl = BuildEmailConfirmationUrl(
                user.Id,
                confirmationCode);

            await _emailSender.SendEmailConfirmationAsync(
                email,
                BuildFullName(person),
                confirmationUrl,
                cancellationToken);

            _dbContext.AuthenticationEvents.Add(new AuthenticationEvent
            {
                UserId = user.Id,
                EventType = AuthenticationEventType.RegistrationSucceeded,
                WasSuccessful = true,
                IpAddressMasked = ClientSecurityData.MaskIpAddress(
                    clientContext.IpAddress),
                DeviceFingerprintHash = SessionTokenService.HashOptional(
                    clientContext.DeviceFingerprint),
                RiskScore = 0,
                CorrelationId = clientContext.CorrelationId,
                OccurredAtUtc = now
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Se registro un nuevo usuario local {UserId} pendiente de verificacion de correo.",
                user.Id);

            return AuthenticationResult<RegistrationResponse>.Success(
                new RegistrationResponse(
                    email,
                    RequiresEmailConfirmation: true));
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);

            var userMessage = exception is InvalidOperationException
                ? exception.Message
                : "No fue posible completar el registro en este momento.";

            _logger.LogError(
                exception,
                "No fue posible completar el registro local para el correo {Email}.",
                email);

            await RecordAuthenticationEventAsync(
                null,
                AuthenticationEventType.RegistrationFailed,
                false,
                exception.Message,
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<RegistrationResponse>.Failure(
                AuthenticationOutcome.RegistrationFailed,
                userMessage);
        }
    }

    public async Task ForgotPasswordAsync(
        ForgotPasswordRequest request,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = NormalizeRequired(request.Email);
        var normalizedEmail = _userManager.NormalizeEmail(email);

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .Include(currentUser => currentUser.Person)
            .SingleOrDefaultAsync(
                currentUser => currentUser.NormalizedEmail == normalizedEmail,
                cancellationToken);

        if (user is null ||
            !user.IsActive ||
            !user.Person.IsActive ||
            user.Person.IsDeleted ||
            !user.EmailConfirmed)
        {
            await RecordAuthenticationEventAsync(
                user?.Id,
                AuthenticationEventType.PasswordReset,
                true,
                "Solicitud aceptada sin revelar el estado de la cuenta.",
                clientContext,
                0,
                cancellationToken);

            return;
        }

        var resetCode = await _userManager.GeneratePasswordResetTokenAsync(
            user);
        var resetUrl = BuildPasswordResetUrl(user.Id, resetCode);

        await _emailSender.SendPasswordResetAsync(
            email,
            BuildFullName(user.Person),
            resetUrl,
            cancellationToken);

        await RecordAuthenticationEventAsync(
            user.Id,
            AuthenticationEventType.PasswordReset,
            true,
            "Se envio un enlace para restablecer la contrasena.",
            clientContext,
            0,
            cancellationToken);
    }

    public async Task<AuthenticationResult<PasswordResetResponse>>
        ResetPasswordAsync(
            ResetPasswordRequest request,
            LoginClientContext clientContext,
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .Include(currentUser => currentUser.Person)
            .SingleOrDefaultAsync(
                currentUser => currentUser.Id == request.UserId,
                cancellationToken);

        if (user is null)
        {
            await RecordAuthenticationEventAsync(
                null,
                AuthenticationEventType.PasswordReset,
                false,
                "No se encontro el usuario del enlace de restablecimiento.",
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<PasswordResetResponse>.Failure(
                AuthenticationOutcome.NotFound,
                "No se encontro la cuenta asociada al enlace.");
        }

        if (!user.IsActive ||
            !user.Person.IsActive ||
            user.Person.IsDeleted)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.PasswordReset,
                false,
                "La cuenta esta inactiva para restablecer la contrasena.",
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<PasswordResetResponse>.Failure(
                AuthenticationOutcome.Inactive,
                "La cuenta no esta disponible.");
        }

        string decodedCode;

        try
        {
            decodedCode = DecodeEmailConfirmationCode(request.Code);
        }
        catch (FormatException)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.PasswordReset,
                false,
                "El codigo de restablecimiento no tiene un formato valido.",
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<PasswordResetResponse>.Failure(
                AuthenticationOutcome.InvalidToken,
                "El enlace para restablecer la contrasena no es valido.");
        }

        var result = await _userManager.ResetPasswordAsync(
            user,
            decodedCode,
            request.Password);

        if (!result.Succeeded)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.PasswordReset,
                false,
                FormatIdentityErrors(result),
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<PasswordResetResponse>.Failure(
                AuthenticationOutcome.InvalidToken,
                "No fue posible restablecer la contrasena con ese enlace.");
        }

        user.UpdatedAtUtc = DateTimeOffset.UtcNow;
        EnsureIdentitySuccess(
            await _userManager.UpdateAsync(user),
            "actualizar el usuario despues del restablecimiento");

        var revokedAtUtc = DateTimeOffset.UtcNow;
        var activeSessions = await _dbContext.UserSessions
            .Where(session =>
                session.UserId == user.Id &&
                session.RevokedAtUtc == null &&
                session.ExpiresAtUtc > revokedAtUtc)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
        {
            session.RevokedAtUtc = revokedAtUtc;
            session.RevokedByUserId = user.Id;
            session.RevocationReason =
                "Sesiones revocadas por restablecimiento de contrasena.";
        }

        await RecordAuthenticationEventAsync(
            user.Id,
            AuthenticationEventType.PasswordReset,
            true,
            "La contrasena fue restablecida correctamente.",
            clientContext,
            0,
            cancellationToken,
            saveImmediately: false);

        if (activeSessions.Count > 0)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.SessionRevoked,
                true,
                $"Se revocaron {activeSessions.Count} sesiones por restablecimiento de contrasena.",
                clientContext,
                0,
                cancellationToken,
                saveImmediately: false);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return AuthenticationResult<PasswordResetResponse>.Success(
            new PasswordResetResponse(Completed: true));
    }

    public async Task<AuthenticationResult<EmailConfirmationResponse>>
        ConfirmEmailAsync(
            Guid userId,
            string code,
            LoginClientContext clientContext,
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                currentUser => currentUser.Id == userId,
                cancellationToken);

        if (user is null)
        {
            await RecordAuthenticationEventAsync(
                null,
                AuthenticationEventType.EmailConfirmationFailed,
                false,
                "No se encontro el usuario del enlace de verificacion.",
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<EmailConfirmationResponse>.Failure(
                AuthenticationOutcome.NotFound,
                "No se encontro la cuenta asociada al enlace.");
        }

        if (user.EmailConfirmed)
        {
            return AuthenticationResult<EmailConfirmationResponse>.Success(
                new EmailConfirmationResponse(
                    user.Email ?? string.Empty,
                    AlreadyConfirmed: true));
        }

        string decodedCode;

        try
        {
            decodedCode = DecodeEmailConfirmationCode(code);
        }
        catch (FormatException)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.EmailConfirmationFailed,
                false,
                "El codigo de verificacion no tiene un formato valido.",
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<EmailConfirmationResponse>.Failure(
                AuthenticationOutcome.InvalidToken,
                "El enlace de verificacion no es valido o ya no esta disponible.");
        }

        user.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var result = await _userManager.ConfirmEmailAsync(
            user,
            decodedCode);

        if (!result.Succeeded)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.EmailConfirmationFailed,
                false,
                FormatIdentityErrors(result),
                clientContext,
                0,
                cancellationToken);

            return AuthenticationResult<EmailConfirmationResponse>.Failure(
                AuthenticationOutcome.InvalidToken,
                "El enlace de verificacion no es valido o ya expiro.");
        }

        await RecordAuthenticationEventAsync(
            user.Id,
            AuthenticationEventType.EmailConfirmed,
            true,
            null,
            clientContext,
            0,
            cancellationToken);

        _logger.LogInformation(
            "El correo del usuario {UserId} fue confirmado correctamente.",
            user.Id);

        return AuthenticationResult<EmailConfirmationResponse>.Success(
            new EmailConfirmationResponse(
                user.Email ?? string.Empty,
                AlreadyConfirmed: false));
    }

    public async Task<MfaStatusResponse> GetMfaStatusAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await GetRequiredUserAsync(userId);
        var authenticatorKey =
            await _userManager.GetAuthenticatorKeyAsync(user);
        var recoveryCodesRemaining =
            await _userManager.CountRecoveryCodesAsync(user);

        return new MfaStatusResponse(
            user.TwoFactorEnabled,
            !string.IsNullOrWhiteSpace(authenticatorKey),
            recoveryCodesRemaining);
    }

    public async Task<AuthenticatorSetupResponse>
        BeginAuthenticatorSetupAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await GetRequiredUserAsync(userId);

        if (user.TwoFactorEnabled)
        {
            throw new InvalidOperationException(
                "El autenticador ya esta habilitado para este usuario.");
        }

        EnsureLocalPasswordForMfa(user);

        var key = await _userManager.GetAuthenticatorKeyAsync(user);

        if (string.IsNullOrWhiteSpace(key))
        {
            user.UpdatedAtUtc = DateTimeOffset.UtcNow;

            EnsureIdentitySuccess(
                await _userManager.ResetAuthenticatorKeyAsync(user),
                "generar la clave del autenticador");

            key = await _userManager.GetAuthenticatorKeyAsync(user);
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "No fue posible generar la clave del autenticador.");
        }

        var email = user.Email;

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException(
                "El usuario no tiene correo electronico.");
        }

        return new AuthenticatorSetupResponse(
            FormatKey(key),
            GenerateAuthenticatorUri(email, key));
    }

    public async Task<RecoveryCodesResponse> EnableAuthenticatorAsync(
        Guid userId,
        string code,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await GetRequiredUserAsync(userId);

        if (user.TwoFactorEnabled)
        {
            throw new InvalidOperationException(
                "El segundo factor ya esta habilitado.");
        }

        EnsureLocalPasswordForMfa(user);

        var normalizedCode = NormalizeAuthenticatorCode(code);

        var valid = await _userManager.VerifyTwoFactorTokenAsync(
            user,
            TokenOptions.DefaultAuthenticatorProvider,
            normalizedCode);

        if (!valid)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.MfaChallenge,
                false,
                "Codigo TOTP invalido.",
                cancellationToken);

            throw new UnauthorizedAccessException(
                "El codigo del autenticador no es valido.");
        }

        user.UpdatedAtUtc = DateTimeOffset.UtcNow;

        EnsureIdentitySuccess(
            await _userManager.SetTwoFactorEnabledAsync(user, true),
            "activar el segundo factor");

        var recoveryCodes =
            await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(
                user,
                Math.Max(1, _mfaOptions.RecoveryCodeCount));

        var codes = recoveryCodes?.ToArray()
            ?? throw new InvalidOperationException(
                "No fue posible generar codigos de recuperacion.");

        await RecordAuthenticationEventAsync(
            user.Id,
            AuthenticationEventType.MfaChallenge,
            true,
            "Segundo factor habilitado.",
            cancellationToken);

        return new RecoveryCodesResponse(codes);
    }

    public async Task<RecoveryCodesResponse> RegenerateRecoveryCodesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await GetRequiredUserAsync(userId);

        if (!user.TwoFactorEnabled)
        {
            throw new InvalidOperationException(
                "El segundo factor no esta habilitado.");
        }

        user.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var recoveryCodes =
            await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(
                user,
                Math.Max(1, _mfaOptions.RecoveryCodeCount));

        await RecordAuthenticationEventAsync(
            user.Id,
            AuthenticationEventType.MfaChallenge,
            true,
            "Codigos de recuperacion regenerados.",
            cancellationToken);

        return new RecoveryCodesResponse(
            recoveryCodes?.ToArray() ?? []);
    }

    public async Task DisableAuthenticatorAsync(
        Guid userId,
        string currentPassword,
        string code,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await GetRequiredUserAsync(userId);

        if (!user.TwoFactorEnabled)
        {
            throw new InvalidOperationException(
                "El segundo factor no esta habilitado.");
        }

        var roles = await _userManager.GetRolesAsync(user);

        if (MfaAccessPolicy.IsPrivileged(roles, _mfaOptions))
        {
            throw new InvalidOperationException(
                "Las cuentas privilegiadas no pueden deshabilitar MFA.");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(
            user,
            currentPassword);

        if (!passwordValid)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.MfaChallenge,
                false,
                "Contrasena actual invalida al deshabilitar MFA.",
                cancellationToken);

            throw new UnauthorizedAccessException(
                "La contrasena actual no es valida.");
        }

        var normalizedCode = NormalizeAuthenticatorCode(code);

        var valid = await _userManager.VerifyTwoFactorTokenAsync(
            user,
            TokenOptions.DefaultAuthenticatorProvider,
            normalizedCode);

        if (!valid)
        {
            await RecordAuthenticationEventAsync(
                user.Id,
                AuthenticationEventType.MfaChallenge,
                false,
                "Codigo TOTP invalido al deshabilitar MFA.",
                cancellationToken);

            throw new UnauthorizedAccessException(
                "El codigo del autenticador no es valido.");
        }

        user.UpdatedAtUtc = DateTimeOffset.UtcNow;

        EnsureIdentitySuccess(
            await _userManager.SetTwoFactorEnabledAsync(user, false),
            "deshabilitar el segundo factor");

        user.UpdatedAtUtc = DateTimeOffset.UtcNow;

        EnsureIdentitySuccess(
            await _userManager.ResetAuthenticatorKeyAsync(user),
            "restablecer la clave del autenticador");

        await RecordAuthenticationEventAsync(
            user.Id,
            AuthenticationEventType.MfaChallenge,
            true,
            "Segundo factor deshabilitado.",
            cancellationToken);
    }

    public async Task<CurrentUserResponse?> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentSession(
                principal,
                out var userId,
                out var sessionId,
                out var sessionKey))
        {
            return null;
        }

        var sessionKeyHash = SessionTokenService.Hash(sessionKey);
        var now = DateTimeOffset.UtcNow;

        var session = await _dbContext.UserSessions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                currentSession =>
                    currentSession.UserSessionId == sessionId &&
                    currentSession.UserId == userId &&
                    currentSession.SessionKeyHash == sessionKeyHash &&
                    currentSession.RevokedAtUtc == null &&
                    currentSession.ExpiresAtUtc > now,
                cancellationToken);

        if (session is null)
        {
            return null;
        }

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .Include(currentUser => currentUser.Person)
            .SingleOrDefaultAsync(
                currentUser => currentUser.Id == userId,
                cancellationToken);

        if (user is null ||
            !user.IsActive ||
            !user.Person.IsActive ||
            user.Person.IsDeleted)
        {
            return null;
        }

        return await BuildCurrentUserAsync(
            user,
            session,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<UserSessionResponse>> GetSessionsAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentSession(
                principal,
                out var userId,
                out var currentSessionId,
                out _))
        {
            return Array.Empty<UserSessionResponse>();
        }

        var sessions = await _dbContext.UserSessions
            .AsNoTracking()
            .Where(session => session.UserId == userId)
            .OrderByDescending(session => session.LastActivityAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);

        return sessions
            .Select(session => new UserSessionResponse(
                session.UserSessionId,
                session.DeviceName,
                session.IpAddressMasked,
                session.RiskLevel.ToString(),
                session.IssuedAtUtc,
                session.LastActivityAtUtc,
                session.ExpiresAtUtc,
                session.RevokedAtUtc,
                session.RevocationReason,
                session.UserSessionId == currentSessionId))
            .ToArray();
    }

    public async Task<bool> LogoutAsync(
        ClaimsPrincipal principal,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        var revoked = false;

        if (TryGetCurrentSession(
                principal,
                out var userId,
                out var sessionId,
                out var sessionKey))
        {
            revoked = await RevokeSessionInternalAsync(
                userId,
                sessionId,
                sessionKey,
                userId,
                "Cierre de sesión del usuario.",
                clientContext,
                AuthenticationEventType.Logout,
                cancellationToken);
        }

        await _signInManager.SignOutAsync();
        return revoked;
    }

    public async Task<bool> RevokeSessionAsync(
        ClaimsPrincipal principal,
        Guid sessionId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentSession(
                principal,
                out var userId,
                out var currentSessionId,
                out var currentSessionKey))
        {
            return false;
        }

        var targetSession = await _dbContext.UserSessions
            .SingleOrDefaultAsync(
                session =>
                    session.UserSessionId == sessionId &&
                    session.UserId == userId,
                cancellationToken);

        if (targetSession is null || targetSession.RevokedAtUtc.HasValue)
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        targetSession.RevokedAtUtc = now;
        targetSession.RevokedByUserId = userId;
        targetSession.RevocationReason =
            sessionId == currentSessionId
                ? "Sesión actual revocada por el usuario."
                : "Sesión revocada por el usuario.";

        await RecordAuthenticationEventAsync(
            userId,
            AuthenticationEventType.SessionRevoked,
            true,
            targetSession.RevocationReason,
            clientContext,
            0,
            cancellationToken,
            saveImmediately: false);

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (sessionId == currentSessionId)
        {
            var currentHash = SessionTokenService.Hash(currentSessionKey);

            if (targetSession.SessionKeyHash == currentHash)
            {
                await _signInManager.SignOutAsync();
            }
        }

        return true;
    }

    public async Task<int> RevokeOtherSessionsAsync(
        ClaimsPrincipal principal,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentSession(
                principal,
                out var userId,
                out var currentSessionId,
                out _))
        {
            return 0;
        }

        var now = DateTimeOffset.UtcNow;
        var sessions = await _dbContext.UserSessions
            .Where(session =>
                session.UserId == userId &&
                session.UserSessionId != currentSessionId &&
                session.RevokedAtUtc == null &&
                session.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            session.RevokedAtUtc = now;
            session.RevokedByUserId = userId;
            session.RevocationReason =
                "Sesión revocada al cerrar las demás sesiones.";
        }

        if (sessions.Count == 0)
        {
            return 0;
        }

        await RecordAuthenticationEventAsync(
            userId,
            AuthenticationEventType.SessionRevoked,
            true,
            $"Se revocaron {sessions.Count} sesiones adicionales.",
            clientContext,
            0,
            cancellationToken,
            saveImmediately: false);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return sessions.Count;
    }

    private async Task<CurrentUserResponse> BuildCurrentUserAsync(
        ApplicationUser user,
        UserSession session,
        CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);

        var permissions = await (
                from userRole in _dbContext.Set<IdentityUserRole<Guid>>()
                join role in _dbContext.Roles
                    on userRole.RoleId equals role.Id
                join rolePermission in _dbContext.RolePermissions
                    on role.Id equals rolePermission.RoleId
                join permission in _dbContext.Permissions
                    on rolePermission.PermissionId equals permission.PermissionId
                where userRole.UserId == user.Id &&
                      role.IsActive &&
                      permission.IsActive &&
                      !permission.IsDeleted
                select permission.Code)
            .Distinct()
            .OrderBy(code => code)
            .ToListAsync(cancellationToken);

        var playerId = await _dbContext.Players
            .AsNoTracking()
            .Where(player => player.PersonId == user.PersonId)
            .Select(player => (Guid?)player.PlayerId)
            .SingleOrDefaultAsync(cancellationToken);

        return new CurrentUserResponse(
            user.Id,
            user.PersonId,
            playerId,
            user.Email ?? string.Empty,
            BuildFullName(user.Person),
            roles.OrderBy(role => role).ToArray(),
            permissions,
            session.UserSessionId,
            session.ExpiresAtUtc);
    }

    private async Task<MfaChallengeResponse> CreateMfaChallengeAsync(
        ApplicationUser user,
        bool rememberMe,
        string? deviceName,
        LoginClientContext clientContext,
        int riskScore,
        SessionRiskLevel riskLevel,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var existingChallenges = await _dbContext.MfaChallenges
            .Where(challenge =>
                challenge.UserId == user.Id &&
                challenge.ConsumedAtUtc == null &&
                challenge.RevokedAtUtc == null &&
                challenge.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);

        foreach (var existingChallenge in existingChallenges)
        {
            existingChallenge.RevokedAtUtc = now;
        }

        var challengeToken = SessionTokenService.GenerateToken();
        var maximumAttempts = Math.Clamp(
            _mfaOptions.MaximumChallengeAttempts,
            1,
            10);
        var expiresAtUtc = now.AddMinutes(Math.Max(
            1,
            _mfaOptions.ChallengeDurationMinutes));
        var challenge = new MfaChallenge
        {
            MfaChallengeId = Guid.NewGuid(),
            UserId = user.Id,
            ChallengeType = MfaChallengeType.AuthenticatorCode,
            ChallengeKeyHash = SessionTokenService.Hash(challengeToken),
            RememberMe = rememberMe,
            DeviceName = NormalizeOptional(deviceName),
            DeviceFingerprintHash = SessionTokenService.HashOptional(
                clientContext.DeviceFingerprint),
            UserAgentHash = SessionTokenService.HashOptional(
                clientContext.UserAgent),
            IpAddressMasked = ClientSecurityData.MaskIpAddress(
                clientContext.IpAddress),
            RiskScore = Math.Clamp(riskScore, 0, 100),
            FailedAttempts = 0,
            MaximumAttempts = maximumAttempts,
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAtUtc,
            CorrelationId = clientContext.CorrelationId
        };

        _dbContext.MfaChallenges.Add(challenge);
        _dbContext.AuthenticationEvents.Add(new AuthenticationEvent
        {
            UserId = user.Id,
            EventType = AuthenticationEventType.MfaChallenge,
            WasSuccessful = true,
            IpAddressMasked = challenge.IpAddressMasked,
            DeviceFingerprintHash = challenge.DeviceFingerprintHash,
            RiskScore = challenge.RiskScore,
            CorrelationId = clientContext.CorrelationId,
            OccurredAtUtc = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        var recoveryCodesRemaining =
            await _userManager.CountRecoveryCodesAsync(user);
        var allowedMethods = recoveryCodesRemaining > 0
            ? new[] { "authenticator", "recovery" }
            : new[] { "authenticator" };

        return new MfaChallengeResponse(
            challengeToken,
            expiresAtUtc,
            maximumAttempts,
            riskLevel.ToString(),
            allowedMethods);
    }

    private async Task<(int Score, SessionRiskLevel Level)> EvaluateRiskAsync(
        Guid userId,
        string? deviceFingerprintHash,
        string? userAgentHash,
        string? ipAddressMasked,
        CancellationToken cancellationToken)
    {
        var score = 0;

        if (deviceFingerprintHash is null)
        {
            score += 25;
        }
        else
        {
            var knownDevice = await _dbContext.UserSessions
                .AsNoTracking()
                .AnyAsync(
                    session =>
                        session.UserId == userId &&
                        session.DeviceFingerprintHash == deviceFingerprintHash,
                    cancellationToken);

            if (!knownDevice)
            {
                score += 35;
            }
        }

        var lastSession = await _dbContext.UserSessions
            .AsNoTracking()
            .Where(session => session.UserId == userId)
            .OrderByDescending(session => session.LastActivityAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastSession is not null)
        {
            if (userAgentHash is not null &&
                lastSession.UserAgentHash is not null &&
                !string.Equals(
                    userAgentHash,
                    lastSession.UserAgentHash,
                    StringComparison.Ordinal))
            {
                score += 15;
            }

            if (ipAddressMasked is not null &&
                lastSession.IpAddressMasked is not null &&
                !string.Equals(
                    ipAddressMasked,
                    lastSession.IpAddressMasked,
                    StringComparison.Ordinal))
            {
                score += 15;
            }
        }

        score = Math.Clamp(score, 0, 100);

        var level = score switch
        {
            <= 20 => SessionRiskLevel.Low,
            <= 50 => SessionRiskLevel.Medium,
            <= 75 => SessionRiskLevel.High,
            _ => SessionRiskLevel.Critical
        };

        return (score, level);
    }

    private async Task<bool> RevokeSessionInternalAsync(
        Guid userId,
        Guid sessionId,
        string sessionKey,
        Guid revokedByUserId,
        string reason,
        LoginClientContext clientContext,
        AuthenticationEventType eventType,
        CancellationToken cancellationToken)
    {
        var sessionKeyHash = SessionTokenService.Hash(sessionKey);

        var session = await _dbContext.UserSessions
            .SingleOrDefaultAsync(
                currentSession =>
                    currentSession.UserSessionId == sessionId &&
                    currentSession.UserId == userId &&
                    currentSession.SessionKeyHash == sessionKeyHash,
                cancellationToken);

        if (session is null || session.RevokedAtUtc.HasValue)
        {
            return false;
        }

        session.RevokedAtUtc = DateTimeOffset.UtcNow;
        session.RevokedByUserId = revokedByUserId;
        session.RevocationReason = reason;

        await RecordAuthenticationEventAsync(
            userId,
            eventType,
            true,
            reason,
            clientContext,
            0,
            cancellationToken,
            saveImmediately: false);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private Task RecordAuthenticationEventAsync(
        Guid? userId,
        AuthenticationEventType eventType,
        bool wasSuccessful,
        string? failureReason,
        CancellationToken cancellationToken,
        int riskScore = 0,
        bool saveImmediately = true)
    {
        return RecordAuthenticationEventAsync(
            userId,
            eventType,
            wasSuccessful,
            failureReason,
            BuildCurrentClientContext(),
            riskScore,
            cancellationToken,
            saveImmediately);
    }

    private async Task RecordAuthenticationEventAsync(
        Guid? userId,
        AuthenticationEventType eventType,
        bool wasSuccessful,
        string? failureReason,
        LoginClientContext clientContext,
        int riskScore,
        CancellationToken cancellationToken,
        bool saveImmediately = true)
    {
        _dbContext.AuthenticationEvents.Add(new AuthenticationEvent
        {
            UserId = userId,
            EventType = eventType,
            WasSuccessful = wasSuccessful,
            FailureReason = NormalizeOptional(failureReason),
            IpAddressMasked = ClientSecurityData.MaskIpAddress(
                clientContext.IpAddress),
            DeviceFingerprintHash = SessionTokenService.HashOptional(
                clientContext.DeviceFingerprint),
            RiskScore = Math.Clamp(riskScore, 0, 100),
            CorrelationId = clientContext.CorrelationId,
            OccurredAtUtc = DateTimeOffset.UtcNow
        });

        if (saveImmediately)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!wasSuccessful ||
            riskScore >= 75 ||
            eventType is AuthenticationEventType.AccountLocked or
                AuthenticationEventType.SessionRevoked or
                AuthenticationEventType.RecoveryCodeUsed)
        {
            _logger.LogWarning(
                "SECURITY_EVENT EventType={EventType} UserId={UserId} Successful={Successful} RiskScore={RiskScore} IpAddressMasked={IpAddressMasked} CorrelationId={CorrelationId}.",
                eventType,
                userId,
                wasSuccessful,
                Math.Clamp(riskScore, 0, 100),
                ClientSecurityData.MaskIpAddress(clientContext.IpAddress),
                clientContext.CorrelationId);
        }
    }

    private async Task<ApplicationUser> GetRequiredUserAsync(Guid userId)
    {
        return await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException(
                "No se encontro el usuario.");
    }

    private LoginClientContext BuildCurrentClientContext()
    {
        var httpContext = _httpContextAccessor.HttpContext;

        return new LoginClientContext(
            httpContext?.Connection.RemoteIpAddress?.ToString(),
            httpContext?.Request.Headers["User-Agent"].ToString(),
            httpContext?.Request.Headers[DeviceFingerprintHeader].ToString(),
            ResolveCorrelationId(httpContext));
    }

    private static Guid ResolveCorrelationId(HttpContext? httpContext)
    {
        var value = httpContext?.Request.Headers[CorrelationIdHeader].ToString();

        return Guid.TryParse(value, out var correlationId)
            ? correlationId
            : Guid.NewGuid();
    }

    private static bool TryGetCurrentSession(
        ClaimsPrincipal principal,
        out Guid userId,
        out Guid sessionId,
        out string sessionKey)
    {
        userId = Guid.Empty;
        sessionId = Guid.Empty;
        sessionKey = string.Empty;

        var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var sessionIdValue = principal.FindFirstValue(CustomClaimTypes.SessionId);
        var sessionKeyValue = principal.FindFirstValue(CustomClaimTypes.SessionKey);

        if (!Guid.TryParse(userIdValue, out userId) ||
            !Guid.TryParse(sessionIdValue, out sessionId) ||
            string.IsNullOrWhiteSpace(sessionKeyValue))
        {
            return false;
        }

        sessionKey = sessionKeyValue;
        return true;
    }

    private static string BuildFullName(Person person)
    {
        return string.Join(
            " ",
            new[]
            {
                person.FirstName,
                person.LastName1,
                person.LastName2
            }.Where(value => !string.IsNullOrWhiteSpace(value)));
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static string NormalizeRequired(string value)
    {
        return value.Trim();
    }

    private static string NormalizeIdentification(string value)
    {
        return value
            .Trim()
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .ToUpperInvariant();
    }

    private async Task<AuthenticationResult<RegistrationResponse>>
        BuildRegistrationFailureAsync(
            IdentityResult result,
            LoginClientContext clientContext,
            CancellationToken cancellationToken)
    {
        var message = FormatIdentityErrors(result);
        var outcome = ResolveRegistrationFailureOutcome(result);
        var userMessage = outcome switch
        {
            AuthenticationOutcome.EmailAlreadyInUse =>
                "Ya existe una cuenta registrada con ese correo.",
            _ => "No fue posible completar el registro."
        };

        await RecordAuthenticationEventAsync(
            null,
            AuthenticationEventType.RegistrationFailed,
            false,
            message,
            clientContext,
            0,
            cancellationToken);

        return AuthenticationResult<RegistrationResponse>.Failure(
            outcome,
            userMessage);
    }

    private static AuthenticationOutcome ResolveRegistrationFailureOutcome(
        IdentityResult result)
    {
        return result.Errors.Any(error =>
                string.Equals(
                    error.Code,
                    nameof(IdentityErrorDescriber.DuplicateEmail),
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    error.Code,
                    nameof(IdentityErrorDescriber.DuplicateUserName),
                    StringComparison.OrdinalIgnoreCase))
            ? AuthenticationOutcome.EmailAlreadyInUse
            : AuthenticationOutcome.RegistrationFailed;
    }

    private string BuildEmailConfirmationUrl(Guid userId, string code)
    {
        var baseUrl = _localRegistrationOptions.PublicBaseUrl?.Trim();

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            var httpContext = _httpContextAccessor.HttpContext
                ?? throw new InvalidOperationException(
                    "No fue posible resolver la URL publica para la verificacion.");

            baseUrl =
                $"{httpContext.Request.Scheme}://" +
                $"{httpContext.Request.Host}" +
                $"{httpContext.Request.PathBase}";
        }

        var baseUri = new Uri(
            baseUrl.EndsWith("/", StringComparison.Ordinal)
                ? baseUrl
                : $"{baseUrl}/",
            UriKind.Absolute);

        var confirmationUri = new Uri(
            baseUri,
            _localRegistrationOptions.ConfirmationPath);

        return QueryHelpers.AddQueryString(
            confirmationUri.ToString(),
            new Dictionary<string, string?>
            {
                ["userId"] = userId.ToString(),
                ["code"] = EncodeEmailConfirmationCode(code)
            });
    }

    private string BuildPasswordResetUrl(Guid userId, string code)
    {
        var baseUrl = _externalAuthenticationOptions.FrontendBaseUrl?.Trim();

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            var httpContext = _httpContextAccessor.HttpContext
                ?? throw new InvalidOperationException(
                    "No fue posible resolver la URL publica para el restablecimiento.");

            baseUrl =
                $"{httpContext.Request.Scheme}://" +
                $"{httpContext.Request.Host}" +
                $"{httpContext.Request.PathBase}";
        }

        var baseUri = new Uri(
            baseUrl.EndsWith("/", StringComparison.Ordinal)
                ? baseUrl
                : $"{baseUrl}/",
            UriKind.Absolute);

        var resetUri = new Uri(
            baseUri,
            _localRegistrationOptions.ResetPasswordPath);

        return QueryHelpers.AddQueryString(
            resetUri.ToString(),
            new Dictionary<string, string?>
            {
                ["userId"] = userId.ToString(),
                ["code"] = EncodeEmailConfirmationCode(code)
            });
    }

    private static string EncodeEmailConfirmationCode(string code)
    {
        return WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(code));
    }

    private static string DecodeEmailConfirmationCode(string code)
    {
        return Encoding.UTF8.GetString(
            WebEncoders.Base64UrlDecode(code));
    }

    private static string FormatIdentityErrors(IdentityResult result)
    {
        return string.Join(
            "; ",
            result.Errors.Select(error =>
                $"{error.Code}: {error.Description}"));
    }

    private static string GenerateAuthenticatorUri(
        string email,
        string unformattedKey)
    {
        const string issuer = "Inter San Carlos";

        return
            $"otpauth://totp/{Uri.EscapeDataString(issuer)}:" +
            $"{Uri.EscapeDataString(email)}" +
            $"?secret={unformattedKey}" +
            $"&issuer={Uri.EscapeDataString(issuer)}" +
            "&digits=6";
    }

    private static string FormatKey(string unformattedKey)
    {
        const int groupSize = 4;

        return string.Join(
            " ",
            Enumerable.Range(
                    0,
                    (unformattedKey.Length + groupSize - 1) / groupSize)
                .Select(index =>
                    unformattedKey.Substring(
                        index * groupSize,
                        Math.Min(
                            groupSize,
                            unformattedKey.Length - index * groupSize)))
                .Select(group => group.ToLowerInvariant()));
    }

    private static string NormalizeAuthenticatorCode(string code)
    {
        return code
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Trim();
    }

    private static void EnsureIdentitySuccess(
        IdentityResult result,
        string operation)
    {
        if (result.Succeeded)
        {
            return;
        }
        throw new InvalidOperationException(
            $"No fue posible {operation}. {FormatIdentityErrors(result)}");
    }

    private static void EnsureLocalPasswordForMfa(ApplicationUser user)
    {
        if (!string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return;
        }

        throw new InvalidOperationException(
            "La cuenta debe tener una contrasena local antes de activar MFA; de lo contrario no podria completar futuros inicios de sesion.");
    }
}
