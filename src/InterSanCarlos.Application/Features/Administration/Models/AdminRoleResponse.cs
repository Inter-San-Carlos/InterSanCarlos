namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed record AdminRoleResponse(
    Guid RoleId,
    string Name,
    string? Description,
    bool IsActive,
    bool IsSystemRole,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyCollection<string> PermissionCodes,
    int AssignedUserCount);
