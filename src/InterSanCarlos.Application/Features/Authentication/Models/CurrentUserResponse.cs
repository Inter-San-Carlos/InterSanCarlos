namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record CurrentUserResponse(
    Guid UserId,
    Guid PersonId,
    Guid? PlayerId,
    string Email,
    string FullName,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions,
    Guid CurrentSessionId,
    DateTimeOffset SessionExpiresAtUtc);
