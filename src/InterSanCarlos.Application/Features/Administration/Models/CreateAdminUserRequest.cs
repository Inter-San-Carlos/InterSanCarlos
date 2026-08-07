using System.ComponentModel.DataAnnotations;

namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed class CreateAdminUserRequest
{
    [Required]
    [StringLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName1 { get; init; } = string.Empty;

    [StringLength(100)]
    public string? LastName2 { get; init; }

    [Required]
    [StringLength(50)]
    public string Identification { get; init; } = string.Empty;

    public DateOnly? BirthDate { get; init; }

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Phone]
    [StringLength(30)]
    public string? Phone { get; init; }

    [StringLength(100)]
    public string? Nationality { get; init; }

    [StringLength(300)]
    public string? Address { get; init; }

    [Required]
    [StringLength(256, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [Compare(nameof(Password))]
    [StringLength(256, MinimumLength = 12)]
    public string ConfirmPassword { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;

    public bool EmailConfirmed { get; init; }

    [MinLength(1)]
    public IReadOnlyCollection<string> Roles { get; init; } = [];
}
