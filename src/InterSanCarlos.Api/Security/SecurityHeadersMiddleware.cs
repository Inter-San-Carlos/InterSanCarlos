using Microsoft.Extensions.Options;

namespace InterSanCarlos.Api.Security;

public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _contentSecurityPolicy;

    public SecurityHeadersMiddleware(
        RequestDelegate next,
        IOptions<WebSecurityOptions> options,
        IWebHostEnvironment environment)
    {
        _next = next;
        _contentSecurityPolicy = BuildContentSecurityPolicy(
            options.Value.ConnectSources,
            includeUpgradeDirective: !environment.IsDevelopment());
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["Content-Security-Policy"] = _contentSecurityPolicy;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] =
                "accelerometer=(), autoplay=(), camera=(), geolocation=(), " +
                "gyroscope=(), magnetometer=(), microphone=(), payment=(), " +
                "usb=()";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers["X-Permitted-Cross-Domain-Policies"] = "none";

            return Task.CompletedTask;
        });

        await _next(context);
    }

    public static string BuildContentSecurityPolicy(
        IEnumerable<string> configuredConnectSources,
        bool includeUpgradeDirective)
    {
        var connectSources = configuredConnectSources
            .Select(source => source.Trim())
            .Where(source => !string.IsNullOrWhiteSpace(source))
            .Select(ValidateSource)
            .Distinct(StringComparer.Ordinal)
            .Prepend("'self'");

        var directives = new List<string>
        {
            "default-src 'self'",
            "script-src 'self'",
            "style-src 'self' 'unsafe-inline'",
            "img-src 'self' data: https:",
            "font-src 'self' data:",
            $"connect-src {string.Join(' ', connectSources)}",
            "object-src 'none'",
            "base-uri 'none'",
            "frame-ancestors 'none'",
            "form-action 'self'"
        };

        if (includeUpgradeDirective)
        {
            directives.Add("upgrade-insecure-requests");
        }

        return string.Join("; ", directives);
    }

    private static string ValidateSource(string source)
    {
        if (source.Contains(';', StringComparison.Ordinal) ||
            source.Any(char.IsWhiteSpace))
        {
            throw new InvalidOperationException(
                $"La fuente CSP '{source}' no es valida.");
        }

        if (source is "'self'" ||
            Uri.TryCreate(source, UriKind.Absolute, out var uri) &&
            uri.Scheme is "https" or "wss")
        {
            return source;
        }

        throw new InvalidOperationException(
            $"La fuente CSP '{source}' debe usar HTTPS o WSS.");
    }
}
