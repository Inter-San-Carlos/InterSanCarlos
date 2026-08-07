namespace InterSanCarlos.Infrastructure.Identity;

public sealed record PermissionDefinition(
    string Code,
    string Module,
    string Name,
    string Description);
