namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record UserSessionResponse(
    Guid UserSessionId,
    string? DeviceName,
    string? IpAddressMasked,
    string RiskLevel,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset LastActivityAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? RevokedAtUtc,
    string? RevocationReason,
    bool IsCurrent);
