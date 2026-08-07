using System.ComponentModel.DataAnnotations;

namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed class RegisterRequest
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

    [Required]
    public DateOnly? BirthDate { get; init; }

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(30)]
    public string Phone { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Nationality { get; init; } = string.Empty;

    [Required]
    [StringLength(300)]
    public string Address { get; init; } = string.Empty;

    [Required]
    [StringLength(256, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [Compare(nameof(Password))]
    [StringLength(256, MinimumLength = 12)]
    public string ConfirmPassword { get; init; } = string.Empty;
}
