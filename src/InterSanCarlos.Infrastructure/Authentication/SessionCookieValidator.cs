using System.Security.Claims;
using InterSanCarlos.Infrastructure.Identity;
using InterSanCarlos.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InterSanCarlos.Infrastructure.Authentication;

public sealed class SessionCookieValidator
{
    private readonly InterSanCarlosDbContext _dbContext;
    private readonly AuthenticationSessionOptions _options;

    public SessionCookieValidator(
        InterSanCarlosDbContext dbContext,
        IOptions<AuthenticationSessionOptions> options)
    {
        _dbContext = dbContext;
        _options = options.Value;
    }

    public async Task ValidateAsync(
        CookieValidatePrincipalContext context,
        CancellationToken cancellationToken = default)
    {
        if (!TryReadClaims(
                context.Principal,
                out var userId,
                out var sessionId,
                out var sessionKey))
        {
            await RejectAsync(context);
            return;
        }

        var sessionKeyHash = SessionTokenService.Hash(sessionKey);
        var now = DateTimeOffset.UtcNow;

        var session = await _dbContext.UserSessions
            .SingleOrDefaultAsync(
                currentSession =>
                    currentSession.UserSessionId == sessionId &&
                    currentSession.UserId == userId &&
                    currentSession.SessionKeyHash == sessionKeyHash,
                cancellationToken);

        if (session is null ||
            session.RevokedAtUtc.HasValue ||
            session.ExpiresAtUtc <= now)
        {
            await RejectAsync(context);
            return;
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
            await RejectAsync(context);
            return;
        }

        var updateInterval = TimeSpan.FromMinutes(
            Math.Max(1, _options.ActivityUpdateMinutes));

        if (now - session.LastActivityAtUtc >= updateInterval)
        {
            session.LastActivityAtUtc = now;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static bool TryReadClaims(
        ClaimsPrincipal? principal,
        out Guid userId,
        out Guid sessionId,
        out string sessionKey)
    {
        userId = Guid.Empty;
        sessionId = Guid.Empty;
        sessionKey = string.Empty;

        var userIdValue = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var sessionIdValue = principal?.FindFirstValue(CustomClaimTypes.SessionId);
        var sessionKeyValue = principal?.FindFirstValue(CustomClaimTypes.SessionKey);

        if (!Guid.TryParse(userIdValue, out userId) ||
            !Guid.TryParse(sessionIdValue, out sessionId) ||
            string.IsNullOrWhiteSpace(sessionKeyValue))
        {
            return false;
        }

        sessionKey = sessionKeyValue;
        return true;
    }

    private static async Task RejectAsync(
        CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();

        await context.HttpContext.SignOutAsync(
            IdentityConstants.ApplicationScheme);
    }
}
