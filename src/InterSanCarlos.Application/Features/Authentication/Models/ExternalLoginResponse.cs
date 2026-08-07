namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record ExternalLoginResponse(
    string Scheme,
    string DisplayName);
