namespace InterSanCarlos.Infrastructure.Authentication;

public static class ExternalAuthenticationProviders
{
    public static readonly ExternalAuthenticationProviderDefinition Google =
        new(
            "Google",
            "Continuar con Google",
            "/signin-google");

    public static readonly ExternalAuthenticationProviderDefinition Microsoft =
        new(
            "Microsoft",
            "Continuar con Microsoft",
            "/signin-microsoft");

    public static readonly ExternalAuthenticationProviderDefinition Apple =
        new(
            "Apple",
            "Continuar con Apple",
            "/signin-apple");

    public static readonly ExternalAuthenticationProviderDefinition Facebook =
        new(
            "Facebook",
            "Continuar con Facebook",
            "/signin-facebook");

    public static readonly IReadOnlyList<
        ExternalAuthenticationProviderDefinition> Catalog =
    [
        Google,
        Microsoft,
        Apple,
        Facebook
    ];

    public static readonly IReadOnlyDictionary<string,
        ExternalAuthenticationProviderDefinition> All =
        Catalog.ToDictionary(
            provider => provider.Scheme,
            provider => provider,
            StringComparer.OrdinalIgnoreCase);

    public static bool TryResolve(
        string? provider,
        out ExternalAuthenticationProviderDefinition definition)
    {
        if (!string.IsNullOrWhiteSpace(provider) &&
            All.TryGetValue(provider, out var resolved))
        {
            definition = resolved;
            return true;
        }

        definition = default!;
        return false;
    }
}

public sealed record ExternalAuthenticationProviderDefinition(
    string Scheme,
    string DisplayName,
    string CallbackPath);
