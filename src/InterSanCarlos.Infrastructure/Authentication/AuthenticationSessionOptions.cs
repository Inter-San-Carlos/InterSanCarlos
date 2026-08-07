namespace InterSanCarlos.Infrastructure.Authentication;

public sealed class AuthenticationSessionOptions
{
    public const string SectionName = "AuthenticationSessions";

    public int SessionDurationHours { get; set; } = 8;

    public int PrivilegedSessionDurationHours { get; set; } = 4;

    public int PersistentSessionDays { get; set; } = 30;

    public bool AllowPersistentPrivilegedSessions { get; set; }

    public int ActivityUpdateMinutes { get; set; } = 5;

    public int MaxActiveSessionsPerUser { get; set; } = 10;
}
