using System.Security.Claims;
using InterSanCarlos.Application.Features.Authentication.Models;
using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Domain.Enums;
using InterSanCarlos.Infrastructure.Identity;
using InterSanCarlos.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InterSanCarlos.Infrastructure.Authentication;

public sealed class ApplicationSessionService
{
    private readonly InterSanCarlosDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AuthenticationSessionOptions _options;
    private readonly MfaPolicyOptions _mfaOptions;
    private readonly ILogger<ApplicationSessionService> _logger;

    public ApplicationSessionService(
        InterSanCarlosDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IOptions<AuthenticationSessionOptions> options,
        IOptions<MfaPolicyOptions> mfaOptions,
        ILogger<ApplicationSessionService> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _signInManager = signInManager;
        _options = options.Value;
        _mfaOptions = mfaOptions.Value;
        _logger = logger;
    }

    public async Task<CurrentUserResponse> SignInAsync(
        ApplicationUser user,
        bool isPersistent,
        string? deviceName,
        LoginClientContext clientContext,
        AuthenticationEventType successEventType,
        CancellationToken cancellationToken = default)
    {
        if (user.Person is null)
        {
            user = await _dbContext.Users
                .IgnoreQueryFilters()
                .Include(currentUser => currentUser.Person)
                .SingleAsync(
                    currentUser => currentUser.Id == user.Id,
                    cancellationToken);
        }

        var roles = await _userManager.GetRolesAsync(user);
        var isPrivileged = MfaAccessPolicy.IsPrivileged(
            roles,
            _mfaOptions);

        if (isPrivileged && !user.TwoFactorEnabled)
        {
            throw new InvalidOperationException(
                "No se puede emitir una sesion privilegiada sin MFA activa.");
        }
        var effectivePersistence = isPersistent &&
            (!isPrivileged || _options.AllowPersistentPrivilegedSessions);
        var sessionDurationHours = isPrivileged
            ? _options.PrivilegedSessionDurationHours
            : _options.SessionDurationHours;

        var now = DateTimeOffset.UtcNow;
        var expiresAtUtc = effectivePersistence
            ? now.AddDays(Math.Max(1, _options.PersistentSessionDays))
            : now.AddHours(Math.Max(1, sessionDurationHours));

        var sessionToken = SessionTokenService.GenerateToken();
        var sessionTokenHash = SessionTokenService.Hash(sessionToken);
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

        await EnforceSessionLimitAsync(
            user.Id,
            now,
            cancellationToken);

        var userSession = new UserSession
        {
            UserSessionId = Guid.NewGuid(),
            UserId = user.Id,
            SessionKeyHash = sessionTokenHash,
            DeviceName = NormalizeOptional(deviceName),
            DeviceFingerprintHash = deviceFingerprintHash,
            UserAgentHash = userAgentHash,
            IpAddressMasked = ipAddressMasked,
            RiskLevel = risk.Level,
            IssuedAtUtc = now,
            LastActivityAtUtc = now,
            ExpiresAtUtc = expiresAtUtc
        };

        user.LastLoginAtUtc = now;
        user.UpdatedAtUtc = now;

        _dbContext.UserSessions.Add(userSession);
        _dbContext.AuthenticationEvents.Add(new AuthenticationEvent
        {
            UserId = user.Id,
            EventType = successEventType,
            WasSuccessful = true,
            IpAddressMasked = ipAddressMasked,
            DeviceFingerprintHash = deviceFingerprintHash,
            RiskScore = risk.Score,
            CorrelationId = clientContext.CorrelationId,
            OccurredAtUtc = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        var authenticationProperties = new AuthenticationProperties
        {
            IsPersistent = effectivePersistence,
            AllowRefresh = false,
            IssuedUtc = now,
            ExpiresUtc = expiresAtUtc
        };

        var additionalClaims = new[]
        {
            new Claim(
                CustomClaimTypes.SessionId,
                userSession.UserSessionId.ToString()),
            new Claim(CustomClaimTypes.SessionKey, sessionToken),
            new Claim(CustomClaimTypes.PersonId, user.PersonId.ToString())
        };

        try
        {
            await _signInManager.SignInWithClaimsAsync(
                user,
                authenticationProperties,
                additionalClaims);
        }
        catch
        {
            userSession.RevokedAtUtc = DateTimeOffset.UtcNow;
            userSession.RevocationReason =
                "No fue posible emitir la cookie de autenticacion.";

            await _dbContext.SaveChangesAsync(cancellationToken);
            throw;
        }

        var currentUser = await BuildCurrentUserAsync(
            user,
            userSession,
            cancellationToken);

        _logger.LogInformation(
            "Sesion emitida correctamente para el usuario {UserId} con sesion {SessionId}.",
            user.Id,
            userSession.UserSessionId);

        if (risk.Level is SessionRiskLevel.High or SessionRiskLevel.Critical)
        {
            _logger.LogWarning(
                "SECURITY_ALERT HighRiskSession UserId={UserId} SessionId={SessionId} RiskLevel={RiskLevel} RiskScore={RiskScore}.",
                user.Id,
                userSession.UserSessionId,
                risk.Level,
                risk.Score);
        }

        return currentUser;
    }

    public async Task<CurrentUserResponse> BuildCurrentUserAsync(
        ApplicationUser user,
        UserSession session,
        CancellationToken cancellationToken = default)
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

    private async Task EnforceSessionLimitAsync(
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var maxSessions = Math.Max(1, _options.MaxActiveSessionsPerUser);

        var activeSessions = await _dbContext.UserSessions
            .Where(session =>
                session.UserId == userId &&
                session.RevokedAtUtc == null &&
                session.ExpiresAtUtc > now)
            .OrderBy(session => session.LastActivityAtUtc)
            .ToListAsync(cancellationToken);

        var sessionsToRevoke = Math.Max(
            0,
            activeSessions.Count - maxSessions + 1);

        foreach (var session in activeSessions.Take(sessionsToRevoke))
        {
            session.RevokedAtUtc = now;
            session.RevokedByUserId = userId;
            session.RevocationReason =
                "Sesion revocada por limite de sesiones activas.";
        }
    }

    private static string BuildFullName(
        Domain.Entities.People.Person person)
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
}
