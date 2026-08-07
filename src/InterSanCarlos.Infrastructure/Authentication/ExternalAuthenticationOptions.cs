using InterSanCarlos.Infrastructure.Identity;

namespace InterSanCarlos.Infrastructure.Authentication;

public sealed class ExternalAuthenticationOptions
{
    public const string SectionName = "ExternalAuthentication";

    public string? FrontendBaseUrl { get; set; }

    public string SuccessPath { get; set; } = "/auth/external-complete";

    public string FailurePath { get; set; } = "/login";

    public bool AutoProvisionPublicUsers { get; set; } = true;

    public string DefaultPublicRole { get; set; } = SystemRoles.Fan;
}
