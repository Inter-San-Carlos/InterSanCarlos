namespace InterSanCarlos.Infrastructure.Authentication;

public sealed class MfaPolicyOptions
{
    public const string SectionName = "MfaPolicy";

    public int ChallengeDurationMinutes { get; set; } = 5;

    public int MaximumChallengeAttempts { get; set; } = 5;

    public int RecoveryCodeCount { get; set; } = 10;

    public bool RequireMfaForHighRiskSessions { get; set; } = true;

    public string[] RequiredRoles { get; set; } =
    [
        "super_admin",
        "admin_club",
        "medical_staff"
    ];

    public bool IsRequiredRole(string role) =>
        RequiredRoles.Contains(role, StringComparer.OrdinalIgnoreCase);
}
