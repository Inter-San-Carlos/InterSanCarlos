namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed record PermissionGroupResponse(
    string Module,
    IReadOnlyCollection<PermissionResponse> Permissions);
