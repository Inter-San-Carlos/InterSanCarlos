namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record MfaChallengeResponse(
    string ChallengeToken,
    DateTimeOffset ExpiresAtUtc,
    int MaximumAttempts,
    string RiskLevel,
    IReadOnlyCollection<string> AllowedMethods);
