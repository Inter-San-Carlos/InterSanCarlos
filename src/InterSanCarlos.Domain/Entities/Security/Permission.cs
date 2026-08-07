using InterSanCarlos.Domain.Common;

namespace InterSanCarlos.Domain.Entities.Security;

public sealed class Permission : AuditableEntity
{
    public Guid PermissionId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Module { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<RolePermission> RolePermissions { get; set; } =
        [];
}
