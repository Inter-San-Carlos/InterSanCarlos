using System.ComponentModel.DataAnnotations;

namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed class CreateRoleRequest
{
    [Required]
    [StringLength(256)]
    public string Name { get; init; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; init; }

    public bool IsActive { get; init; } = true;

    public IReadOnlyCollection<string> PermissionCodes { get; init; } = [];
}
