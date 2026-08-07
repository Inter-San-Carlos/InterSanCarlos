using InterSanCarlos.Infrastructure.Identity;

namespace InterSanCarlos.Infrastructure.Authentication;

public sealed class LocalRegistrationOptions
{
    public const string SectionName = "LocalRegistration";

    public string? PublicBaseUrl { get; set; }

    public string ConfirmationPath { get; set; } = "/api/auth/confirm-email";

    public string ResetPasswordPath { get; set; } =
        "/recuperar/restablecer";

    public string DefaultPublicRole { get; set; } = SystemRoles.Fan;
}
