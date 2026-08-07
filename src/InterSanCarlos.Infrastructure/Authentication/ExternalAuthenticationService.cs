using System.Security.Claims;
using InterSanCarlos.Application.Features.Authentication.Interfaces;
using InterSanCarlos.Application.Features.Authentication.Models;
using InterSanCarlos.Domain.Entities.People;
using InterSanCarlos.Domain.Enums;
using InterSanCarlos.Infrastructure.Identity;
using InterSanCarlos.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InterSanCarlos.Infrastructure.Authentication;

public sealed class ExternalAuthenticationService :
    IExternalAuthenticationService
{
    private readonly InterSanCarlosDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IAuthenticationSchemeProvider _schemeProvider;
    private readonly ApplicationSessionService _applicationSessionService;
    private readonly ExternalAuthenticationOptions _options;
    private readonly MfaPolicyOptions _mfaPolicyOptions;
    private readonly ILogger<ExternalAuthenticationService> _logger;

    public ExternalAuthenticationService(
        InterSanCarlosDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IAuthenticationSchemeProvider schemeProvider,
        ApplicationSessionService applicationSessionService,
        IOptions<ExternalAuthenticationOptions> options,
        IOptions<MfaPolicyOptions> mfaPolicyOptions,
        ILogger<ExternalAuthenticationService> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _signInManager = signInManager;
        _schemeProvider = schemeProvider;
        _applicationSessionService = applicationSessionService;
        _options = options.Value;
        _mfaPolicyOptions = mfaPolicyOptions.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<ExternalAuthenticationProviderResponse>>
        GetProvidersAsync(
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var providers =
            new List<ExternalAuthenticationProviderResponse>();

        foreach (var provider in ExternalAuthenticationProviders.Catalog)
        {
            var enabled = await IsProviderEnabledAsync(
                provider.Scheme,
                cancellationToken);

            if (!enabled)
            {
                continue;
            }

            providers.Add(new ExternalAuthenticationProviderResponse(
                provider.Scheme,
                provider.DisplayName,
                enabled));
        }

        return providers;
    }

    public async Task<bool> IsProviderEnabledAsync(
        string provider,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!ExternalAuthenticationProviders.TryResolve(
                provider,
                out var definition))
        {
            return false;
        }

        return await _schemeProvider.GetSchemeAsync(definition.Scheme)
            is not null;
    }

    public async Task<ExternalAuthenticationResult> HandleLoginCallbackAsync(
        string provider,
        bool rememberMe,
        string? deviceName,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        if (!await IsProviderEnabledAsync(provider, cancellationToken))
        {
            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.ProviderNotEnabled,
                provider,
                "El proveedor externo no esta habilitado.",
                IsLinkFlow: false);
        }

        var externalInfo =
            await _signInManager.GetExternalLoginInfoAsync();

        if (externalInfo is null)
        {
            await RecordAuthenticationEventAsync(
                null,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "No fue posible obtener la identidad externa.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.ExternalIdentityUnavailable,
                provider,
                "No fue posible obtener la identidad externa.",
                IsLinkFlow: false);
        }

        if (!string.Equals(
                externalInfo.LoginProvider,
                provider,
                StringComparison.OrdinalIgnoreCase))
        {
            await RecordAuthenticationEventAsync(
                null,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "La identidad externa no coincide con el proveedor solicitado.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.ProviderMismatch,
                provider,
                "La identidad externa no coincide con el proveedor solicitado.",
                IsLinkFlow: false);
        }

        var user = await _userManager.FindByLoginAsync(
            externalInfo.LoginProvider,
            externalInfo.ProviderKey);

        if (user is not null)
        {
            var linkedUser = await _dbContext.Users
                .IgnoreQueryFilters()
                .Include(currentUser => currentUser.Person)
                .SingleAsync(
                    currentUser => currentUser.Id == user.Id,
                    cancellationToken);

            if (!IsUserEligible(linkedUser))
            {
                await RecordAuthenticationEventAsync(
                    linkedUser.Id,
                    AuthenticationEventType.ExternalLoginFailed,
                    false,
                    "Usuario o persona inactiva para login externo.",
                    clientContext,
                    cancellationToken);

                return new ExternalAuthenticationResult(
                    ExternalAuthenticationOutcome.UserInactive,
                    provider,
                    "La cuenta no esta disponible.",
                    IsLinkFlow: false);
            }

            var roles = await _userManager.GetRolesAsync(linkedUser);

            if (linkedUser.TwoFactorEnabled ||
                MfaAccessPolicy.IsPrivileged(roles, _mfaPolicyOptions))
            {
                await RecordAuthenticationEventAsync(
                    linkedUser.Id,
                    AuthenticationEventType.ExternalLoginFailed,
                    false,
                    "Login externo redirigido al flujo local con MFA.",
                    clientContext,
                    cancellationToken);

                return new ExternalAuthenticationResult(
                    ExternalAuthenticationOutcome.MfaRequired,
                    provider,
                    "Esta cuenta debe iniciar sesion con correo, contrasena y MFA.",
                    IsLinkFlow: false);
            }

            var currentUser = await _applicationSessionService.SignInAsync(
                linkedUser,
                rememberMe,
                deviceName,
                clientContext,
                AuthenticationEventType.ExternalLoginSucceeded,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.Success,
                provider,
                "Inicio de sesion externo completado correctamente.",
                IsLinkFlow: false,
                User: currentUser);
        }

        var email = ResolveEmail(externalInfo.Principal);

        if (string.IsNullOrWhiteSpace(email))
        {
            await RecordAuthenticationEventAsync(
                null,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "El proveedor externo no devolvio un correo electronico.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.EmailMissing,
                provider,
                "El proveedor externo no devolvio un correo electronico.",
                IsLinkFlow: false);
        }

        var normalizedEmail = _userManager.NormalizeEmail(email);
        var existingUserByEmail = await _dbContext.Users
            .IgnoreQueryFilters()
            .Include(currentUser => currentUser.Person)
            .SingleOrDefaultAsync(
                currentUser => currentUser.NormalizedEmail == normalizedEmail,
                cancellationToken);

        if (existingUserByEmail is not null)
        {
            await RecordAuthenticationEventAsync(
                existingUserByEmail.Id,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "Ya existe una cuenta local con el mismo correo.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.ExistingEmailConflict,
                provider,
                "Ya existe una cuenta con ese correo. Vincula el proveedor desde una sesion autenticada.",
                IsLinkFlow: false);
        }

        if (!_options.AutoProvisionPublicUsers)
        {
            await RecordAuthenticationEventAsync(
                null,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "El autorregistro con proveedores externos esta deshabilitado.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.AutoProvisioningDisabled,
                provider,
                "El autorregistro con proveedores externos no esta habilitado.",
                IsLinkFlow: false);
        }

        ApplicationUser provisionedUser;

        try
        {
            provisionedUser = await ProvisionExternalUserAsync(
                email,
                externalInfo,
                cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "No fue posible provisionar el usuario externo para {Provider} y correo {Email}.",
                provider,
                email);

            await RecordAuthenticationEventAsync(
                null,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "No fue posible provisionar la cuenta externa.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.UserProvisioningFailed,
                provider,
                "No fue posible provisionar la cuenta externa.",
                IsLinkFlow: false);
        }

        if (!IsUserEligible(provisionedUser))
        {
            await RecordAuthenticationEventAsync(
                provisionedUser.Id,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "La cuenta provisionada quedo inactiva o incompleta.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.UserProvisioningFailed,
                provider,
                "No fue posible provisionar la cuenta externa.",
                IsLinkFlow: false);
        }

        var provisionedCurrentUser =
            await _applicationSessionService.SignInAsync(
                provisionedUser,
                rememberMe,
                deviceName,
                clientContext,
                AuthenticationEventType.ExternalLoginSucceeded,
                cancellationToken);

        return new ExternalAuthenticationResult(
            ExternalAuthenticationOutcome.Success,
            provider,
            "Inicio de sesion externo completado correctamente.",
            IsLinkFlow: false,
            CreatedUser: true,
            User: provisionedCurrentUser);
    }

    public async Task<ExternalAuthenticationResult> HandleLinkCallbackAsync(
        string provider,
        Guid userId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        if (!await IsProviderEnabledAsync(provider, cancellationToken))
        {
            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.ProviderNotEnabled,
                provider,
                "El proveedor externo no esta habilitado.",
                IsLinkFlow: true);
        }

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .Include(currentUser => currentUser.Person)
            .SingleOrDefaultAsync(
                currentUser => currentUser.Id == userId,
                cancellationToken);

        if (user is null || !IsUserEligible(user))
        {
            await RecordAuthenticationEventAsync(
                userId,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "No se encontro el usuario para vincular el proveedor.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.InvalidLinkState,
                provider,
                "No se encontro el usuario para vincular el proveedor.",
                IsLinkFlow: true);
        }

        var externalInfo =
            await _signInManager.GetExternalLoginInfoAsync(userId.ToString());

        if (externalInfo is null)
        {
            await RecordAuthenticationEventAsync(
                userId,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "No fue posible validar la vinculacion del proveedor.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.InvalidLinkState,
                provider,
                "No fue posible validar la vinculacion del proveedor.",
                IsLinkFlow: true);
        }

        if (!string.Equals(
                externalInfo.LoginProvider,
                provider,
                StringComparison.OrdinalIgnoreCase))
        {
            await RecordAuthenticationEventAsync(
                userId,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "El proveedor devuelto no coincide con la vinculacion solicitada.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.ProviderMismatch,
                provider,
                "El proveedor devuelto no coincide con la vinculacion solicitada.",
                IsLinkFlow: true);
        }

        var linkedUser = await _userManager.FindByLoginAsync(
            externalInfo.LoginProvider,
            externalInfo.ProviderKey);

        if (linkedUser is not null && linkedUser.Id != user.Id)
        {
            await RecordAuthenticationEventAsync(
                userId,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "El proveedor ya esta vinculado a otra cuenta.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.LinkConflict,
                provider,
                "El proveedor ya esta vinculado a otra cuenta.",
                IsLinkFlow: true);
        }

        var currentLogins = await _userManager.GetLoginsAsync(user);

        if (currentLogins.Any(login =>
                string.Equals(
                    login.LoginProvider,
                    externalInfo.LoginProvider,
                    StringComparison.OrdinalIgnoreCase)))
        {
            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.LinkConflict,
                provider,
                "La cuenta ya tiene un proveedor vinculado con ese esquema.",
                IsLinkFlow: true);
        }

        try
        {
            EnsureIdentitySuccess(
                await _userManager.AddLoginAsync(user, externalInfo),
                "vincular el proveedor externo");
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "No fue posible vincular el proveedor {Provider} para el usuario {UserId}.",
                provider,
                user.Id);

            await RecordAuthenticationEventAsync(
                userId,
                AuthenticationEventType.ExternalLoginFailed,
                false,
                "No fue posible vincular el proveedor externo.",
                clientContext,
                cancellationToken);

            return new ExternalAuthenticationResult(
                ExternalAuthenticationOutcome.LinkConflict,
                provider,
                "No fue posible vincular el proveedor externo.",
                IsLinkFlow: true);
        }

        await RecordAuthenticationEventAsync(
            user.Id,
            AuthenticationEventType.ExternalLoginLinked,
            true,
            $"Proveedor vinculado: {provider}.",
            clientContext,
            cancellationToken);

        return new ExternalAuthenticationResult(
            ExternalAuthenticationOutcome.LinkSucceeded,
            provider,
            "Proveedor vinculado correctamente.",
            IsLinkFlow: true);
    }

    public async Task<IReadOnlyCollection<ExternalLoginResponse>>
        GetExternalLoginsAsync(
            ClaimsPrincipal principal,
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await GetRequiredUserAsync(principal, cancellationToken);
        var logins = await _userManager.GetLoginsAsync(user);

        return logins
            .Select(login => new ExternalLoginResponse(
                login.LoginProvider,
                ResolveDisplayName(login.LoginProvider)))
            .OrderBy(login => login.DisplayName)
            .ToArray();
    }

    public async Task<bool> UnlinkExternalLoginAsync(
        ClaimsPrincipal principal,
        string provider,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!ExternalAuthenticationProviders.TryResolve(
                provider,
                out var definition))
        {
            return false;
        }

        var user = await GetRequiredUserAsync(principal, cancellationToken);
        var logins = await _userManager.GetLoginsAsync(user);
        var login = logins.SingleOrDefault(currentLogin =>
            string.Equals(
                currentLogin.LoginProvider,
                definition.Scheme,
                StringComparison.OrdinalIgnoreCase));

        if (login is null)
        {
            return false;
        }

        var hasPassword = await _userManager.HasPasswordAsync(user);

        if (!hasPassword && logins.Count == 1)
        {
            throw new InvalidOperationException(
                "No es posible desvincular el ultimo proveedor externo sin una credencial alternativa.");
        }

        EnsureIdentitySuccess(
            await _userManager.RemoveLoginAsync(
                user,
                login.LoginProvider,
                login.ProviderKey),
            "desvincular el proveedor externo");

        user.UpdatedAtUtc = DateTimeOffset.UtcNow;

        EnsureIdentitySuccess(
            await _userManager.UpdateAsync(user),
            "actualizar el usuario tras desvincular el proveedor externo");

        await RecordAuthenticationEventAsync(
            user.Id,
            AuthenticationEventType.ExternalLoginUnlinked,
            true,
            $"Proveedor desvinculado: {definition.Scheme}.",
            clientContext,
            cancellationToken);

        return true;
    }

    private async Task<ApplicationUser> ProvisionExternalUserAsync(
        string email,
        ExternalLoginInfo externalInfo,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var (firstName, lastName1, lastName2) = ResolveNames(
            externalInfo.Principal,
            email);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            var person = new Person
            {
                PersonId = Guid.NewGuid(),
                FirstName = firstName,
                LastName1 = lastName1,
                LastName2 = lastName2,
                Email = email,
                IsActive = true,
                IsDeleted = false,
                CreatedAtUtc = now
            };

            _dbContext.People.Add(person);
            await _dbContext.SaveChangesAsync(cancellationToken);

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                PersonId = person.PersonId,
                Person = person,
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                IsActive = true,
                LockoutEnabled = true,
                CreatedAtUtc = now
            };

            EnsureIdentitySuccess(
                await _userManager.CreateAsync(user),
                "crear el usuario externo");

            EnsureIdentitySuccess(
                await _userManager.AddLoginAsync(user, externalInfo),
                "registrar el login externo");

            EnsureIdentitySuccess(
                await _userManager.AddToRoleAsync(
                    user,
                    _options.DefaultPublicRole),
                $"asignar el rol '{_options.DefaultPublicRole}'");

            await transaction.CommitAsync(cancellationToken);

            return await _dbContext.Users
                .IgnoreQueryFilters()
                .Include(currentUser => currentUser.Person)
                .SingleAsync(
                    currentUser => currentUser.Id == user.Id,
                    cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private async Task<ApplicationUser> GetRequiredUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(value, out var userId))
        {
            throw new UnauthorizedAccessException(
                "La identidad autenticada no contiene un usuario valido.");
        }

        return await _dbContext.Users
            .IgnoreQueryFilters()
            .Include(currentUser => currentUser.Person)
            .SingleAsync(
                currentUser => currentUser.Id == userId,
                cancellationToken);
    }

    private async Task RecordAuthenticationEventAsync(
        Guid? userId,
        AuthenticationEventType eventType,
        bool wasSuccessful,
        string? failureReason,
        LoginClientContext clientContext,
        CancellationToken cancellationToken,
        int riskScore = 0)
    {
        _dbContext.AuthenticationEvents.Add(
            new Domain.Entities.Security.AuthenticationEvent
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

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static bool IsUserEligible(ApplicationUser user)
    {
        return user.IsActive &&
               user.Person is not null &&
               user.Person.IsActive &&
               !user.Person.IsDeleted;
    }

    private static string ResolveDisplayName(string provider)
    {
        return ExternalAuthenticationProviders.TryResolve(
            provider,
            out var definition)
            ? definition.DisplayName
            : provider;
    }

    private static string? ResolveEmail(ClaimsPrincipal principal)
    {
        return NormalizeOptional(
            principal.FindFirstValue(ClaimTypes.Email) ??
            principal.FindFirstValue("email") ??
            principal.FindFirstValue("preferred_username"));
    }

    private static (string FirstName, string LastName1, string? LastName2)
        ResolveNames(
            ClaimsPrincipal principal,
            string email)
    {
        var givenName = NormalizeOptional(
            principal.FindFirstValue(ClaimTypes.GivenName));
        var surname = NormalizeOptional(
            principal.FindFirstValue(ClaimTypes.Surname));

        if (!string.IsNullOrWhiteSpace(givenName) &&
            !string.IsNullOrWhiteSpace(surname))
        {
            return (givenName, surname, null);
        }

        var displayName = NormalizeOptional(
            principal.FindFirstValue(ClaimTypes.Name));

        if (!string.IsNullOrWhiteSpace(displayName))
        {
            var parts = displayName.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

            if (parts.Length >= 2)
            {
                return (
                    parts[0],
                    parts[^1],
                    parts.Length > 2
                        ? string.Join(" ", parts.Skip(1).Take(parts.Length - 2))
                        : null);
            }

            return (parts[0], "External", null);
        }

        var fallback = email.Split('@', 2)[0].Trim();
        return (fallback, "External", null);
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static void EnsureIdentitySuccess(
        IdentityResult result,
        string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join(
            "; ",
            result.Errors.Select(error =>
                $"{error.Code}: {error.Description}"));

        throw new InvalidOperationException(
            $"No fue posible {operation}. {errors}");
    }
}
