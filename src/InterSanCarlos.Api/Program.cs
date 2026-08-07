using System.Security.Claims;
using System.Threading.RateLimiting;
using InterSanCarlos.Application.Features.Administration.Interfaces;
using InterSanCarlos.Application.Features.Authentication.Interfaces;
using InterSanCarlos.Api.Security;
using InterSanCarlos.Infrastructure.Administration;
using InterSanCarlos.Infrastructure.Audit;
using InterSanCarlos.Infrastructure.Authentication;
using InterSanCarlos.Infrastructure.Authorization;
using InterSanCarlos.Infrastructure.Email;
using InterSanCarlos.Infrastructure.Identity;
using InterSanCarlos.Infrastructure.Persistence;
using InterSanCarlos.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using AuthenticationServiceContract =
    InterSanCarlos.Application.Features.Authentication.Interfaces
        .IAuthenticationService;
using AuthenticationServiceImplementation =
    InterSanCarlos.Infrastructure.Authentication.AuthenticationService;
using ExternalAuthenticationServiceContract =
    InterSanCarlos.Application.Features.Authentication.Interfaces
        .IExternalAuthenticationService;
using ExternalAuthenticationServiceImplementation =
    InterSanCarlos.Infrastructure.Authentication
        .ExternalAuthenticationService;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "No se encontró ConnectionStrings:DefaultConnection.");

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];
var corsEnabled = builder.Configuration.GetValue<bool>("Cors:Enabled");

ValidateSecurityConfiguration(
    builder.Configuration,
    builder.Environment,
    allowedOrigins,
    corsEnabled);

builder.Services.AddDbContext<InterSanCarlosDbContext>(options =>
{
    options.UseSqlServer(
        connectionString,
        sqlServerOptions =>
        {
            sqlServerOptions.MigrationsAssembly(
                typeof(InterSanCarlosDbContext).Assembly.FullName);
        });
});

var authenticationBuilder = builder.Services
    .AddAuthentication(IdentityConstants.ApplicationScheme);

authenticationBuilder.AddIdentityCookies();
TryAddGoogleAuthentication(authenticationBuilder, builder.Configuration);
TryAddFacebookAuthentication(authenticationBuilder, builder.Configuration);

builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = true;

        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);
    })
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<InterSanCarlosDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(10);
});

builder.Services.Configure<CookieAuthenticationOptions>(
    IdentityConstants.ApplicationScheme,
    options =>
    {
        options.Cookie.Name = "__Host-ISC-Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.IsEssential = true;
        options.Cookie.Path = "/";

        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = false;

        options.Events.OnValidatePrincipal = async context =>
        {
            var sessionId = context.Principal?
                .FindFirst(CustomClaimTypes.SessionId)?.Value;
            var sessionKey = context.Principal?
                .FindFirst(CustomClaimTypes.SessionKey)?.Value;
            var personId = context.Principal?
                .FindFirst(CustomClaimTypes.PersonId)?.Value;

            await SecurityStampValidator.ValidatePrincipalAsync(context);

            if (context.Principal?.Identity?.IsAuthenticated != true)
            {
                return;
            }

            if (context.Principal.Identity is ClaimsIdentity identity)
            {
                var claimsRestored = false;

                claimsRestored |= AddClaimIfMissing(
                    identity,
                    CustomClaimTypes.SessionId,
                    sessionId);
                claimsRestored |= AddClaimIfMissing(
                    identity,
                    CustomClaimTypes.SessionKey,
                    sessionKey);
                claimsRestored |= AddClaimIfMissing(
                    identity,
                    CustomClaimTypes.PersonId,
                    personId);

                if (claimsRestored)
                {
                    context.ShouldRenew = true;
                }
            }

            var validator = context.HttpContext.RequestServices
                .GetRequiredService<SessionCookieValidator>();

            await validator.ValidateAsync(
                context,
                context.HttpContext.RequestAborted);
        };

        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode =
                StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

builder.Services.Configure<CookieAuthenticationOptions>(
    IdentityConstants.ExternalScheme,
    options =>
    {
        options.Cookie.Name = "__Host-ISC-External";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.IsEssential = true;
        options.Cookie.Path = "/";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
        options.SlidingExpiration = false;
    });

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "__Host-ISC-CSRF";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.IsEssential = true;
    options.Cookie.Path = "/";
});

builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
    options.Preload = true;
});

if (!builder.Environment.IsDevelopment())
{
    var forwardedAllowedHosts = builder.Configuration["AllowedHosts"]?
        .Split(
            ';',
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries) ?? [];

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders =
            ForwardedHeaders.XForwardedFor |
            ForwardedHeaders.XForwardedProto |
            ForwardedHeaders.XForwardedHost;
        options.ForwardLimit = 2;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();

        foreach (var host in forwardedAllowedHosts)
        {
            options.AllowedHosts.Add(host);
        }
    });
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy<string>(
        "auth-login",
        httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey:
                    httpContext.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));

    options.AddPolicy<string>(
        "auth-forgot-password",
        httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey:
                    httpContext.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(5),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));

    options.AddPolicy<string>(
        "auth-mfa",
        httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey:
                    httpContext.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
});

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder(
            IdentityConstants.ApplicationScheme)
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddSingleton<
    IAuthorizationPolicyProvider,
    PermissionAuthorizationPolicyProvider>();
builder.Services.AddScoped<
    IAuthorizationHandler,
    PermissionAuthorizationHandler>();

builder.Services.Configure<AuthenticationSessionOptions>(
    builder.Configuration.GetSection(
        AuthenticationSessionOptions.SectionName));
builder.Services.Configure<LocalRegistrationOptions>(
    builder.Configuration.GetSection(
        LocalRegistrationOptions.SectionName));
builder.Services.Configure<ExternalAuthenticationOptions>(
    builder.Configuration.GetSection(
        ExternalAuthenticationOptions.SectionName));
builder.Services.Configure<EmailDeliveryOptions>(
    builder.Configuration.GetSection(
        EmailDeliveryOptions.SectionName));
builder.Services.Configure<MfaPolicyOptions>(
    builder.Configuration.GetSection(
        MfaPolicyOptions.SectionName));
builder.Services.Configure<WebSecurityOptions>(
    builder.Configuration.GetSection(
        WebSecurityOptions.SectionName));

builder.Services.AddScoped<
    AuthenticationServiceContract,
    AuthenticationServiceImplementation>();
builder.Services.AddScoped<IAdministrationService, AdministrationService>();
builder.Services.AddScoped<IAccountEmailSender, SmtpAccountEmailSender>();
builder.Services.AddScoped<AuditLogService>();
builder.Services.AddScoped<ApplicationSessionService>();
builder.Services.AddScoped<
    ExternalAuthenticationServiceContract,
    ExternalAuthenticationServiceImplementation>();
builder.Services.AddScoped<SessionCookieValidator>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

builder.Services.Configure<InitialAdminOptions>(
    builder.Configuration.GetSection(
        InitialAdminOptions.SectionName));
builder.Services.AddScoped<InitialDataSeeder>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseForwardedHeaders();
}

var seedInitialData = builder.Configuration.GetValue<bool>(
    "DatabaseInitialization:SeedInitialData");

if (seedInitialData)
{
    await app.Services.SeedInitialDataAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments("/auth-test"))
        {
            if (context.Request.Path == "/auth-test")
            {
                context.Response.Redirect("/auth-test/");
                return;
            }
        }

        await next();
    });

    app.MapGet("/auth-test/", (IWebHostEnvironment environment) =>
        Results.File(
            Path.Combine(
                environment.WebRootPath ?? string.Empty,
                "auth-test",
                "index.html"),
            "text/html; charset=utf-8"));
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseHttpsRedirection();

if (!app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments("/auth-test"))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        await next();
    });
}

app.UseStaticFiles();

if (corsEnabled)
{
    app.UseCors("Frontend");
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }))
    .AllowAnonymous();
app.MapControllers();
app.MapFallback((
        HttpContext context,
        IWebHostEnvironment environment) =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            return Results.NotFound();
        }

        var indexPath = Path.Combine(
            environment.WebRootPath ?? string.Empty,
            "index.html");

        return File.Exists(indexPath)
            ? Results.File(indexPath, "text/html; charset=utf-8")
            : Results.NotFound();
    })
    .AllowAnonymous();

app.Run();

static void ValidateSecurityConfiguration(
    IConfiguration configuration,
    IWebHostEnvironment environment,
    string[] allowedOrigins,
    bool corsEnabled)
{
    if (corsEnabled && allowedOrigins.Length == 0)
    {
        throw new InvalidOperationException(
            "Cors:AllowedOrigins es obligatorio cuando CORS esta habilitado.");
    }

    if (environment.IsDevelopment())
    {
        return;
    }

    var allowedHosts = configuration["AllowedHosts"];

    if (string.IsNullOrWhiteSpace(allowedHosts) ||
        allowedHosts.Split(';', StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries).Any(host => host == "*"))
    {
        throw new InvalidOperationException(
            "AllowedHosts debe contener hosts explicitos fuera de desarrollo.");
    }

    var explicitAllowedHosts = allowedHosts.Split(
        ';',
        StringSplitOptions.RemoveEmptyEntries |
        StringSplitOptions.TrimEntries);

    if (allowedOrigins.Any(origin =>
            !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps))
    {
        throw new InvalidOperationException(
            "Todos los origenes CORS deben usar HTTPS fuera de desarrollo.");
    }

    var mfaPolicy = configuration
        .GetSection(MfaPolicyOptions.SectionName)
        .Get<MfaPolicyOptions>() ?? new MfaPolicyOptions();
    var requiredRoles = new[]
    {
        SystemRoles.SuperAdmin,
        SystemRoles.AdminClub,
        SystemRoles.MedicalStaff
    };

    if (!mfaPolicy.RequireMfaForHighRiskSessions ||
        requiredRoles.Any(role => !mfaPolicy.IsRequiredRole(role)))
    {
        throw new InvalidOperationException(
            "La politica MFA productiva debe cubrir riesgo alto y todos los roles privilegiados.");
    }

    var sessionOptions = configuration
        .GetSection(AuthenticationSessionOptions.SectionName)
        .Get<AuthenticationSessionOptions>() ??
        new AuthenticationSessionOptions();

    if (sessionOptions.PrivilegedSessionDurationHours > 4 ||
        sessionOptions.AllowPersistentPrivilegedSessions)
    {
        throw new InvalidOperationException(
            "Las sesiones privilegiadas no pueden superar 4h ni ser persistentes.");
    }

    ValidateCanonicalHttpsUrl(
        configuration["LocalRegistration:PublicBaseUrl"],
        "LocalRegistration:PublicBaseUrl",
        explicitAllowedHosts);
    ValidateCanonicalHttpsUrl(
        configuration["ExternalAuthentication:FrontendBaseUrl"],
        "ExternalAuthentication:FrontendBaseUrl",
        explicitAllowedHosts);
}

static void ValidateCanonicalHttpsUrl(
    string? value,
    string key,
    IReadOnlyCollection<string> allowedHosts)
{
    if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
        uri.Scheme != Uri.UriSchemeHttps ||
        !string.IsNullOrEmpty(uri.UserInfo) ||
        !string.IsNullOrEmpty(uri.Query) ||
        !string.IsNullOrEmpty(uri.Fragment) ||
        !allowedHosts.Contains(uri.IdnHost, StringComparer.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            $"{key} debe ser una URL HTTPS canonica de un host permitido fuera de desarrollo.");
    }
}

static bool AddClaimIfMissing(
    ClaimsIdentity identity,
    string claimType,
    string? claimValue)
{
    if (string.IsNullOrWhiteSpace(claimValue) ||
        identity.HasClaim(claim => claim.Type == claimType))
    {
        return false;
    }

    identity.AddClaim(new Claim(claimType, claimValue));
    return true;
}

static void TryAddGoogleAuthentication(
    Microsoft.AspNetCore.Authentication.AuthenticationBuilder
        authenticationBuilder,
    IConfiguration configuration)
{
    if (!configuration.GetValue<bool>("Authentication:Google:Enabled"))
    {
        return;
    }

    authenticationBuilder.AddGoogle(
        ExternalAuthenticationProviders.Google.Scheme,
        options =>
        {
            options.SignInScheme = IdentityConstants.ExternalScheme;
            options.ClientId =
                configuration["Authentication:Google:ClientId"]
                ?? throw new InvalidOperationException(
                    "No se configuro el ClientId de Google.");
            options.ClientSecret =
                configuration["Authentication:Google:ClientSecret"]
                ?? throw new InvalidOperationException(
                    "No se configuro el ClientSecret de Google.");
            options.CallbackPath =
                ExternalAuthenticationProviders.Google.CallbackPath;
            options.SaveTokens = false;
        });
}

static void TryAddFacebookAuthentication(
    Microsoft.AspNetCore.Authentication.AuthenticationBuilder
        authenticationBuilder,
    IConfiguration configuration)
{
    if (!configuration.GetValue<bool>("Authentication:Facebook:Enabled"))
    {
        return;
    }

    authenticationBuilder.AddFacebook(
        ExternalAuthenticationProviders.Facebook.Scheme,
        options =>
        {
            options.SignInScheme = IdentityConstants.ExternalScheme;
            options.AppId =
                configuration["Authentication:Facebook:AppId"]
                ?? throw new InvalidOperationException(
                    "Falta el AppId de Facebook.");
            options.AppSecret =
                configuration["Authentication:Facebook:AppSecret"]
                ?? throw new InvalidOperationException(
                    "Falta el AppSecret de Facebook.");
            options.CallbackPath =
                ExternalAuthenticationProviders.Facebook.CallbackPath;
            options.SaveTokens = false;

            options.Scope.Add("email");

            options.Fields.Add("id");
            options.Fields.Add("name");
            options.Fields.Add("first_name");
            options.Fields.Add("last_name");
            options.Fields.Add("email");
        });
}

public partial class Program;
