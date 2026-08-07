using System.ComponentModel.DataAnnotations;

namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;
}
