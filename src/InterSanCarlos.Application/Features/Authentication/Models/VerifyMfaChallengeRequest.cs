using System.ComponentModel.DataAnnotations;

namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed class VerifyMfaChallengeRequest
{
    [Required]
    [StringLength(128, MinimumLength = 32)]
    public string ChallengeToken { get; init; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 6)]
    public string Code { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(authenticator|recovery)$")]
    public string Method { get; init; } = "authenticator";
}
