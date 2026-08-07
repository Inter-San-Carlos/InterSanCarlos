using InterSanCarlos.Domain.Enums;

namespace InterSanCarlos.Domain.Entities.Security;

public sealed class UserSession
{
    public Guid UserSessionId { get; set; }

    public Guid UserId { get; set; }

    // Hash del identificador de la sesion. Nunca se almacena el token real.
    public string SessionKeyHash { get; set; } = string.Empty;

    public string? DeviceName { get; set; }

    public string? DeviceFingerprintHash { get; set; }

    public string? UserAgentHash { get; set; }

    public string? IpAddressMasked { get; set; }

    public SessionRiskLevel RiskLevel { get; set; } =
        SessionRiskLevel.Low;

    public DateTimeOffset IssuedAtUtc { get; set; } =
        DateTimeOffset.UtcNow;

    public DateTimeOffset LastActivityAtUtc { get; set; } =
        DateTimeOffset.UtcNow;

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public Guid? RevokedByUserId { get; set; }

    public string? RevocationReason { get; set; }

    public byte[] RowVersion { get; set; } = [];
}
