using InterSanCarlos.Domain.Enums;

namespace InterSanCarlos.Infrastructure.Authentication;

public static class MfaAccessPolicy
{
    public static bool IsPrivileged(
        IEnumerable<string> roles,
        MfaPolicyOptions options)
    {
        return roles.Any(options.IsRequiredRole);
    }

    public static bool RequiresChallenge(
        bool twoFactorEnabled,
        bool isPrivileged,
        SessionRiskLevel riskLevel,
        MfaPolicyOptions options)
    {
        if (isPrivileged)
        {
            return true;
        }

        if (!twoFactorEnabled)
        {
            return false;
        }

        // Users who opted into MFA always receive its protection. The risk
        // switch guarantees that High/Critical sessions can never bypass it.
        return options.RequireMfaForHighRiskSessions
            ? riskLevel is SessionRiskLevel.High or SessionRiskLevel.Critical ||
              twoFactorEnabled
            : twoFactorEnabled;
    }
}
