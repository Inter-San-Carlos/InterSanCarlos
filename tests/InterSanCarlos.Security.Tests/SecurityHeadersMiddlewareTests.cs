using InterSanCarlos.Api.Security;

namespace InterSanCarlos.Security.Tests;

public sealed class SecurityHeadersMiddlewareTests
{
    [Fact]
    public void ProductionPolicyContainsMandatoryDirectives()
    {
        var policy = SecurityHeadersMiddleware.BuildContentSecurityPolicy(
            ["https://api.intersancarlos.com"],
            includeUpgradeDirective: true);

        Assert.Contains("default-src 'self'", policy);
        Assert.Contains("object-src 'none'", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
        Assert.Contains("form-action 'self'", policy);
        Assert.Contains("upgrade-insecure-requests", policy);
        Assert.Contains(
            "connect-src 'self' https://api.intersancarlos.com",
            policy);
    }

    [Fact]
    public void PolicyRejectsDirectiveInjection()
    {
        Assert.Throws<InvalidOperationException>(() =>
            SecurityHeadersMiddleware.BuildContentSecurityPolicy(
                ["https://safe.example; script-src *"],
                includeUpgradeDirective: true));
    }
}
