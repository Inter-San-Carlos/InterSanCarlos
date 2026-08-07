namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record RegistrationResponse(
    string Email,
    bool RequiresEmailConfirmation);
