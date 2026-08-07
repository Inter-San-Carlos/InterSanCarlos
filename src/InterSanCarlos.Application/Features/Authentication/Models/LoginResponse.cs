namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record LoginResponse(
    CurrentUserResponse? User,
    MfaChallengeResponse? MfaChallenge = null)
{
    public bool RequiresMfa => MfaChallenge is not null;
}
