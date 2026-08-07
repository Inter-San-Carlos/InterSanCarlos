namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record LoginClientContext(
    string? IpAddress,
    string? UserAgent,
    string? DeviceFingerprint,
    Guid CorrelationId);
