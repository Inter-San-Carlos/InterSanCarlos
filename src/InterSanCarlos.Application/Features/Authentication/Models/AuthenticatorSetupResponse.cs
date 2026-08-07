namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record AuthenticatorSetupResponse(
    string SharedKey,
    string AuthenticatorUri);
