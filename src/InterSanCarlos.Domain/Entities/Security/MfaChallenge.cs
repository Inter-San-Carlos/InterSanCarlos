using InterSanCarlos.Domain.Enums;

namespace InterSanCarlos.Domain.Entities.Security;

public sealed class MfaChallenge
{
    public Guid MfaChallengeId { get; set; }

    public Guid UserId { get; set; }

    public MfaChallengeType ChallengeType { get; set; }

    public string ChallengeKeyHash { get; set; } = string.Empty;

    public bool RememberMe { get; set; }

    public string? DeviceName { get; set; }

    public string? DeviceFingerprintHash { get; set; }

    public string? UserAgentHash { get; set; }

    public string? IpAddressMasked { get; set; }

    public int RiskScore { get; set; }

    public int FailedAttempts { get; set; }

    public int MaximumAttempts { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } =
        DateTimeOffset.UtcNow;

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset? ConsumedAtUtc { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public Guid CorrelationId { get; set; }

    public byte[] RowVersion { get; set; } = [];
}
