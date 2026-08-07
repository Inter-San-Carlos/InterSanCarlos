namespace InterSanCarlos.Domain.Entities.Security;

public sealed class RolePermission
{
    public Guid RoleId { get; set; }

    public Guid PermissionId { get; set; }

    public DateTimeOffset AssignedAtUtc { get; set; } =
        DateTimeOffset.UtcNow;

    public Guid? AssignedByUserId { get; set; }

    public Permission Permission { get; set; } = null!;
}
