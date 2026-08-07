namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record EmailConfirmationResponse(
    string Email,
    bool AlreadyConfirmed);
