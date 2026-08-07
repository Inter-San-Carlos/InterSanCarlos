namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record ExternalAuthenticationResult(
    ExternalAuthenticationOutcome Outcome,
    string Provider,
    string Message,
    bool IsLinkFlow,
    bool CreatedUser = false,
    CurrentUserResponse? User = null)
{
    public bool Succeeded =>
        Outcome is ExternalAuthenticationOutcome.Success or
        ExternalAuthenticationOutcome.LinkSucceeded;
}
