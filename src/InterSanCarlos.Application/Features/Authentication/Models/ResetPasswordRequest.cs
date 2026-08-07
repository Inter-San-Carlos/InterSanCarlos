using System.ComponentModel.DataAnnotations;

namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed class ResetPasswordRequest
{
    [Required]
    public Guid UserId { get; init; }

    [Required]
    public string Code { get; init; } = string.Empty;

    [Required]
    [StringLength(256, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [Compare(nameof(Password))]
    [StringLength(256, MinimumLength = 12)]
    public string ConfirmPassword { get; init; } = string.Empty;
}
