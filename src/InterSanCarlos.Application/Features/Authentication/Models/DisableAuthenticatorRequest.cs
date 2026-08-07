using System.ComponentModel.DataAnnotations;

namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed class DisableAuthenticatorRequest
{
    [Required]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required]
    public string Code { get; init; } = string.Empty;
}
