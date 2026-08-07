namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record ExternalAuthenticationProviderResponse(
    string Scheme,
    string DisplayName,
    bool Enabled);
