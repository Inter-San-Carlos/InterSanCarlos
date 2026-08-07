namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed record PermissionResponse(
    Guid PermissionId,
    string Code,
    string Module,
    string Name,
    string? Description,
    bool IsActive);
