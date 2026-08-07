using System.Net;
using System.Net.Http.Json;
using InterSanCarlos.Api.Controllers;
using InterSanCarlos.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace InterSanCarlos.Security.Tests;

public sealed class ProductionSecurityIntegrationTests :
    IClassFixture<ProductionApiFactory>
{
    private readonly ProductionApiFactory _factory;

    public ProductionSecurityIntegrationTests(ProductionApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthResponseHasGlobalSecurityHeadersAndHsts()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            "max-age=31536000; includeSubDomains; preload",
            Header(response, "Strict-Transport-Security"));
        Assert.Contains(
            "default-src 'self'",
            Header(response, "Content-Security-Policy"));
        Assert.Equal("DENY", Header(response, "X-Frame-Options"));
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal(
            "no-referrer",
            Header(response, "Referrer-Policy"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task UnknownHostIsRejected()
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Host = "untrusted.example";

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DevelopmentAuthenticationHarnessIsNotExposed()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/auth-test/");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains(
            "default-src 'self'",
            Header(response, "Content-Security-Policy"));
    }

    [Fact]
    public void ControllerSecurityArchitectureIsClosedByDefault()
    {
        using var client = CreateClient();
        var mvcOptions = _factory.Services
            .GetRequiredService<IOptions<MvcOptions>>()
            .Value;
        var authorizationOptions = _factory.Services
            .GetRequiredService<IOptions<AuthorizationOptions>>()
            .Value;

        Assert.Contains(
            mvcOptions.Filters,
            filter => filter is AutoValidateAntiforgeryTokenAttribute);
        Assert.NotNull(authorizationOptions.FallbackPolicy);

        var controllerEndpoints = _factory.Services
            .GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .Select(endpoint => new
            {
                Endpoint = endpoint,
                Action = endpoint.Metadata
                    .GetMetadata<ControllerActionDescriptor>(),
                Methods = endpoint.Metadata
                    .GetMetadata<HttpMethodMetadata>()
            })
            .Where(item => item.Action is not null)
            .ToArray();

        Assert.NotEmpty(controllerEndpoints);

        var anonymousEndpoints = controllerEndpoints
            .Where(item => item.Endpoint.Metadata
                .GetMetadata<IAllowAnonymous>() is not null)
            .SelectMany(item => item.Methods!.HttpMethods.Select(method =>
                $"{method} {((RouteEndpoint)item.Endpoint).RoutePattern.RawText}"))
            .OrderBy(value => value)
            .ToArray();

        var expectedAnonymousEndpoints = new[]
        {
            "GET api/auth/confirm-email",
            "GET api/auth/csrf-token",
            "GET api/auth/external/callback",
            "GET api/auth/external/providers",
            "GET api/auth/external/{provider}/start",
            "POST api/auth/forgot-password",
            "POST api/auth/login",
            "POST api/auth/mfa/challenge/verify",
            "POST api/auth/register",
            "POST api/auth/reset-password"
        };

        Assert.Equal(
            expectedAnonymousEndpoints.Length,
            anonymousEndpoints.Length);
        Assert.All(
            expectedAnonymousEndpoints,
            endpoint => Assert.Contains(endpoint, anonymousEndpoints));

        var administrationEndpoints = controllerEndpoints
            .Where(item => item.Action!.ControllerTypeInfo.AsType() ==
                typeof(AdministrationController))
            .ToArray();

        Assert.NotEmpty(administrationEndpoints);
        Assert.All(administrationEndpoints, item =>
            Assert.Contains(
                item.Action!.MethodInfo.GetCustomAttributes(
                    typeof(HasPermissionAttribute),
                    inherit: true),
                attribute => attribute is HasPermissionAttribute));
    }

    [Fact]
    public async Task CriticalEndpointControlsAreEffectiveAtRuntime()
    {
        using var client = CreateClient();
        using var loginWithoutCsrf = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = "nobody@example.invalid",
                password = "NotARealPassword!123",
                rememberMe = false,
                deviceName = "security-test"
            });
        using var logoutWithoutAuthentication = await client.PostAsync(
            "/api/auth/logout",
            content: null);
        using var administrationWithoutPermission = await client.GetAsync(
            "/api/admin/users");
        using var unknownApi = await client.GetAsync(
            "/api/not-a-real-endpoint");

        Assert.Equal(HttpStatusCode.BadRequest, loginWithoutCsrf.StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            logoutWithoutAuthentication.StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            administrationWithoutPermission.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownApi.StatusCode);

        AssertSecurityHeaders(loginWithoutCsrf);
        AssertSecurityHeaders(logoutWithoutAuthentication);
        AssertSecurityHeaders(administrationWithoutPermission);
        AssertSecurityHeaders(unknownApi);
    }

    [Fact]
    public async Task UntrustedCorsOriginDoesNotReceiveCredentials()
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", "https://untrusted.example");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task DevelopmentOmitsHstsAndUpgradeDirective()
    {
        using var factory = new DevelopmentApiFactory();
        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri("https://localhost")
            });
        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
        Assert.DoesNotContain(
            "upgrade-insecure-requests",
            Header(response, "Content-Security-Policy"));
    }

    private HttpClient CreateClient()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://intersancarlos.test")
        });
    }

    private static string Header(
        HttpResponseMessage response,
        string name)
    {
        Assert.True(response.Headers.TryGetValues(name, out var values));
        return Assert.Single(values);
    }

    private static void AssertSecurityHeaders(HttpResponseMessage response)
    {
        Assert.Equal(
            "max-age=31536000; includeSubDomains; preload",
            Header(response, "Strict-Transport-Security"));
        Assert.Contains(
            "default-src 'self'",
            Header(response, "Content-Security-Policy"));
        Assert.Equal("DENY", Header(response, "X-Frame-Options"));
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
    }
}

public sealed class ProductionApiFactory : WebApplicationFactory<Program>
{
    private const string ConnectionVariable =
        "ConnectionStrings__DefaultConnection";
    private readonly string? _originalConnection;

    public ProductionApiFactory()
    {
        _originalConnection = Environment.GetEnvironmentVariable(
            ConnectionVariable);
        Environment.SetEnvironmentVariable(
            ConnectionVariable,
            "Server=(localdb)\\MSSQLLocalDB;Database=ISC-Security-Tests;Trusted_Connection=True;TrustServerCertificate=True");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AllowedHosts"] =
                    "intersancarlos.test;www.intersancarlos.com",
                ["DatabaseInitialization:SeedInitialData"] = "false"
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Environment.SetEnvironmentVariable(
            ConnectionVariable,
            _originalConnection);
    }
}

public sealed class DevelopmentApiFactory : WebApplicationFactory<Program>
{
    private readonly Dictionary<string, string?> _originalVariables = new();

    public DevelopmentApiFactory()
    {
        SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection",
            "Server=(localdb)\\MSSQLLocalDB;Database=ISC-Security-Tests;Trusted_Connection=True;TrustServerCertificate=True");
        SetEnvironmentVariable(
            "DatabaseInitialization__SeedInitialData",
            "false");
        SetEnvironmentVariable("Authentication__Google__Enabled", "false");
        SetEnvironmentVariable("Authentication__Facebook__Enabled", "false");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        foreach (var variable in _originalVariables)
        {
            Environment.SetEnvironmentVariable(variable.Key, variable.Value);
        }
    }

    private void SetEnvironmentVariable(string name, string value)
    {
        _originalVariables[name] = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
    }
}
