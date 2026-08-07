using InterSanCarlos.Domain.Enums;

namespace InterSanCarlos.Domain.Entities.Security;

public sealed class AuthenticationEvent
{
    public long AuthenticationEventId { get; set; }

    public Guid? UserId { get; set; }

    public AuthenticationEventType EventType { get; set; }

    public bool WasSuccessful { get; set; }

    public string? FailureReason { get; set; }

    public string? IpAddressMasked { get; set; }

    public string? DeviceFingerprintHash { get; set; }

    public int RiskScore { get; set; }

    public Guid CorrelationId { get; set; }

    public DateTimeOffset OccurredAtUtc { get; set; } =
        DateTimeOffset.UtcNow;
}
