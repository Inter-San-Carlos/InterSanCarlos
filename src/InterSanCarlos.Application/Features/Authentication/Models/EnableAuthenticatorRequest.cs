using System.ComponentModel.DataAnnotations;

namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed class EnableAuthenticatorRequest
{
    [Required]
    [StringLength(8, MinimumLength = 6)]
    public string Code { get; init; } = string.Empty;
}
