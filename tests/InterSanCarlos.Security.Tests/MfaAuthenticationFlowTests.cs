using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using InterSanCarlos.Application.Features.Administration.Interfaces;
using InterSanCarlos.Application.Features.Administration.Models;
using InterSanCarlos.Application.Features.Authentication.Interfaces;
using InterSanCarlos.Application.Features.Authentication.Models;
using InterSanCarlos.Domain.Entities.People;
using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Domain.Enums;
using InterSanCarlos.Infrastructure.Administration;
using InterSanCarlos.Infrastructure.Authentication;
using InterSanCarlos.Infrastructure.Audit;
using InterSanCarlos.Infrastructure.Email;
using InterSanCarlos.Infrastructure.Identity;
using InterSanCarlos.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using AuthenticationServiceContract =
    InterSanCarlos.Application.Features.Authentication.Interfaces
        .IAuthenticationService;
using AuthenticationServiceImplementation =
    InterSanCarlos.Infrastructure.Authentication.AuthenticationService;

namespace InterSanCarlos.Security.Tests;

public sealed class MfaAuthenticationFlowTests
{
    private const string ValidPassword = "Security-Test-Password!2026";

    [Fact]
    public async Task PrivilegedPasswordLoginWithoutMfaIsBlocked()
    {
        await using var harness = await AuthenticationHarness.CreateAsync();
        var user = await harness.CreateUserAsync(
            SystemRoles.AdminClub,
            twoFactorEnabled: false);
        harness.ActivateHttpContext();

        var result = await harness.AuthenticationService.LoginAsync(
            LoginRequest(user.Email!),
            ClientContext());

        Assert.Equal(
            AuthenticationOutcome.MfaEnrollmentRequired,
            result.Outcome);
        Assert.Null(result.Value);
        Assert.Empty(harness.DbContext.MfaChallenges);
    }

    [Fact]
    public async Task PrivilegedPasswordLoginWithMfaCreatesBoundChallenge()
    {
        await using var harness = await AuthenticationHarness.CreateAsync();
        var user = await harness.CreateUserAsync(
            SystemRoles.MedicalStaff,
            twoFactorEnabled: true);
        var context = ClientContext();
        harness.ActivateHttpContext();

        var result = await harness.AuthenticationService.LoginAsync(
            LoginRequest(user.Email!, rememberMe: true),
            context);

        Assert.Equal(AuthenticationOutcome.RequiresTwoFactor, result.Outcome);
        var response = Assert.IsType<LoginResponse>(result.Value);
        var publicChallenge = Assert.IsType<MfaChallengeResponse>(
            response.MfaChallenge);
        var storedChallenge = Assert.Single(harness.DbContext.MfaChallenges);

        Assert.True(response.RequiresMfa);
        Assert.Null(response.User);
        Assert.DoesNotContain(
            publicChallenge.ChallengeToken,
            storedChallenge.ChallengeKeyHash,
            StringComparison.Ordinal);
        Assert.Equal(5, storedChallenge.MaximumAttempts);
        Assert.Equal(0, storedChallenge.FailedAttempts);
        Assert.True(storedChallenge.RememberMe);
        Assert.NotNull(storedChallenge.DeviceFingerprintHash);
        Assert.NotNull(storedChallenge.UserAgentHash);
        Assert.InRange(
            storedChallenge.ExpiresAtUtc - storedChallenge.CreatedAtUtc,
            TimeSpan.FromMinutes(4.9),
            TimeSpan.FromMinutes(5.1));
    }

    [Fact]
    public async Task PrivilegedPersistentRequestBecomesFourHourSessionCookie()
    {
        await using var harness = await AuthenticationHarness.CreateAsync();
        var user = await harness.CreateUserAsync(
            SystemRoles.SuperAdmin,
            twoFactorEnabled: true);
        var issuedAfter = DateTimeOffset.UtcNow;
        harness.ActivateHttpContext();

        var currentUser = await harness.ApplicationSessionService.SignInAsync(
            user,
            isPersistent: true,
            deviceName: "security-test",
            ClientContext(),
            AuthenticationEventType.LoginSucceeded);

        var session = Assert.Single(harness.DbContext.UserSessions);
        var setCookie = harness.HttpContext.Response.Headers.SetCookie
            .ToString();

        Assert.Equal(
            session.ExpiresAtUtc,
            currentUser.SessionExpiresAtUtc);
        Assert.InRange(
            session.ExpiresAtUtc,
            issuedAfter.AddHours(3.99),
            issuedAfter.AddHours(4.01));
        Assert.DoesNotContain(
            "expires=",
            setCookie,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "max-age=",
            setCookie,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TotpChallengeIsSingleUseAndRejectsReplay()
    {
        await using var harness = await AuthenticationHarness.CreateAsync();
        var user = await harness.CreateUserAsync(
            SystemRoles.AdminClub,
            twoFactorEnabled: true);
        var context = ClientContext();
        harness.ActivateHttpContext();
        var login = await harness.AuthenticationService.LoginAsync(
            LoginRequest(user.Email!),
            context);
        var challenge = Assert.IsType<MfaChallengeResponse>(
            Assert.IsType<LoginResponse>(login.Value).MfaChallenge);
        var code = await GenerateAuthenticatorCodeAsync(
            harness.UserManager,
            user);

        harness.ActivateHttpContext();
        var verified = await harness.AuthenticationService
            .VerifyMfaChallengeAsync(
                new VerifyMfaChallengeRequest
                {
                    ChallengeToken = challenge.ChallengeToken,
                    Code = code,
                    Method = "authenticator"
                },
                context);
        harness.ActivateHttpContext();
        var replay = await harness.AuthenticationService
            .VerifyMfaChallengeAsync(
                new VerifyMfaChallengeRequest
                {
                    ChallengeToken = challenge.ChallengeToken,
                    Code = code,
                    Method = "authenticator"
                },
                context);

        Assert.True(verified.Succeeded);
        Assert.Equal(AuthenticationOutcome.Success, verified.Outcome);
        Assert.Equal(
            AuthenticationOutcome.MfaChallengeInvalid,
            replay.Outcome);
        Assert.NotNull(Assert.Single(
            harness.DbContext.MfaChallenges).ConsumedAtUtc);
        Assert.Single(harness.DbContext.UserSessions);
    }

    [Fact]
    public async Task MfaAttemptsExpiryAndRecoveryCodeAreEnforced()
    {
        await using var harness = await AuthenticationHarness.CreateAsync();
        var user = await harness.CreateUserAsync(
            SystemRoles.MedicalStaff,
            twoFactorEnabled: true);
        var context = ClientContext();
        var currentCode = await GenerateAuthenticatorCodeAsync(
            harness.UserManager,
            user);
        var invalidCode = string.Concat(currentCode.Select(character =>
            character == '9' ? '0' : (char)(character + 1)));
        harness.ActivateHttpContext();
        var login = await harness.AuthenticationService.LoginAsync(
            LoginRequest(user.Email!),
            context);
        var attemptChallenge = Assert.IsType<MfaChallengeResponse>(
            Assert.IsType<LoginResponse>(login.Value).MfaChallenge);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            harness.ActivateHttpContext();
            var rejected = await harness.AuthenticationService
                .VerifyMfaChallengeAsync(
                    new VerifyMfaChallengeRequest
                    {
                        ChallengeToken = attemptChallenge.ChallengeToken,
                        Code = invalidCode,
                        Method = "authenticator"
                    },
                    context);
            Assert.Equal(
                AuthenticationOutcome.MfaChallengeInvalid,
                rejected.Outcome);
        }

        var exhaustedChallenge = Assert.Single(
            harness.DbContext.MfaChallenges);
        Assert.Equal(5, exhaustedChallenge.FailedAttempts);
        Assert.NotNull(exhaustedChallenge.RevokedAtUtc);

        harness.ActivateHttpContext();
        var expiryLogin = await harness.AuthenticationService.LoginAsync(
            LoginRequest(user.Email!),
            context);
        var expiryChallenge = Assert.IsType<MfaChallengeResponse>(
            Assert.IsType<LoginResponse>(expiryLogin.Value).MfaChallenge);
        var storedExpiryChallenge = harness.DbContext.MfaChallenges
            .Single(item => item.ConsumedAtUtc == null &&
                item.RevokedAtUtc == null);
        storedExpiryChallenge.ExpiresAtUtc = DateTimeOffset.UtcNow
            .AddSeconds(-1);
        await harness.DbContext.SaveChangesAsync();
        harness.ActivateHttpContext();
        var expired = await harness.AuthenticationService
            .VerifyMfaChallengeAsync(
                new VerifyMfaChallengeRequest
                {
                    ChallengeToken = expiryChallenge.ChallengeToken,
                    Code = currentCode,
                    Method = "authenticator"
                },
                context);
        Assert.Equal(
            AuthenticationOutcome.MfaChallengeInvalid,
            expired.Outcome);

        var recoveryCodes = (await harness.UserManager
            .GenerateNewTwoFactorRecoveryCodesAsync(user, 10))!
            .ToArray();
        Assert.Equal(10, recoveryCodes.Length);
        var recoveryCode = recoveryCodes[0];
        harness.ActivateHttpContext();
        var recoveryLogin = await harness.AuthenticationService.LoginAsync(
            LoginRequest(user.Email!),
            context);
        var recoveryChallenge = Assert.IsType<MfaChallengeResponse>(
            Assert.IsType<LoginResponse>(recoveryLogin.Value).MfaChallenge);
        harness.ActivateHttpContext();
        var recovered = await harness.AuthenticationService
            .VerifyMfaChallengeAsync(
                new VerifyMfaChallengeRequest
                {
                    ChallengeToken = recoveryChallenge.ChallengeToken,
                    Code = recoveryCode,
                    Method = "recovery"
                },
                context);
        Assert.True(recovered.Succeeded);

        harness.ActivateHttpContext();
        var reuseLogin = await harness.AuthenticationService.LoginAsync(
            LoginRequest(user.Email!),
            context);
        var reuseChallenge = Assert.IsType<MfaChallengeResponse>(
            Assert.IsType<LoginResponse>(reuseLogin.Value).MfaChallenge);
        harness.ActivateHttpContext();
        var reused = await harness.AuthenticationService
            .VerifyMfaChallengeAsync(
                new VerifyMfaChallengeRequest
                {
                    ChallengeToken = reuseChallenge.ChallengeToken,
                    Code = recoveryCode,
                    Method = "recovery"
                },
                context);

        Assert.Equal(
            AuthenticationOutcome.MfaChallengeInvalid,
            reused.Outcome);
        Assert.Equal(
            9,
            await harness.UserManager.CountRecoveryCodesAsync(user));
    }

    [Fact]
    public async Task PrivilegedRoleRequiresMfaAndRevokesAuditedSessions()
    {
        await using var harness = await AuthenticationHarness.CreateAsync();
        var user = await harness.CreateUserAsync(
            SystemRoles.Fan,
            twoFactorEnabled: false);
        await harness.EnsureRoleAsync(SystemRoles.AdminClub);
        var request = new UpdateAdminUserRequest
        {
            FirstName = user.Person.FirstName,
            LastName1 = user.Person.LastName1,
            Identification = user.Person.Identification!,
            Email = user.Email!,
            IsActive = true,
            EmailConfirmed = true,
            Roles = [SystemRoles.AdminClub]
        };
        var actorUserId = Guid.NewGuid();
        var clientContext = ClientContext();

        var rejection = await Assert.ThrowsAsync<InvalidOperationException>(
            () => harness.AdministrationService.UpdateUserAsync(
                user.Id,
                request,
                actorUserId,
                clientContext));

        Assert.Contains("MFA", rejection.Message, StringComparison.Ordinal);
        Assert.Empty(harness.DbContext.AuditLogs);

        Assert.True((await harness.UserManager.ResetAuthenticatorKeyAsync(
            user)).Succeeded);
        Assert.True((await harness.UserManager.SetTwoFactorEnabledAsync(
            user,
            true)).Succeeded);
        var activeSession = new UserSession
        {
            UserSessionId = Guid.NewGuid(),
            UserId = user.Id,
            SessionKeyHash = new string('a', 64),
            IssuedAtUtc = DateTimeOffset.UtcNow,
            LastActivityAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddHours(8)
        };
        harness.DbContext.UserSessions.Add(activeSession);
        await harness.DbContext.SaveChangesAsync();

        var updated = await harness.AdministrationService.UpdateUserAsync(
            user.Id,
            request,
            actorUserId,
            clientContext);

        Assert.Contains(SystemRoles.AdminClub, updated.Roles);
        Assert.NotNull(activeSession.RevokedAtUtc);
        Assert.Equal(actorUserId, activeSession.RevokedByUserId);
        Assert.Contains(
            "cambio de rol",
            activeSession.RevocationReason,
            StringComparison.OrdinalIgnoreCase);
        var audit = Assert.Single(harness.DbContext.AuditLogs);
        Assert.Equal("UpdateUser", audit.Action);
        Assert.Equal(user.Id.ToString(), audit.RecordId);
        Assert.Equal(clientContext.CorrelationId, audit.CorrelationId);
        Assert.Contains("revokedSessions", audit.NewValuesJson);
        Assert.Contains(
            harness.LogMessages,
            message => message.Contains(
                "SECURITY_AUDIT",
                StringComparison.Ordinal));
        Assert.Contains(
            harness.LogMessages,
            message => message.Contains(
                "AdministrativeAccessChanged",
            StringComparison.Ordinal));
    }

    [Fact]
    public async Task HighRiskMfaSessionChallengesAndEmitsAlert()
    {
        await using var harness = await AuthenticationHarness.CreateAsync();
        var user = await harness.CreateUserAsync(
            SystemRoles.Fan,
            twoFactorEnabled: true);
        harness.DbContext.UserSessions.Add(new UserSession
        {
            UserSessionId = Guid.NewGuid(),
            UserId = user.Id,
            SessionKeyHash = new string('b', 64),
            UserAgentHash = Sha256("Previous-Agent/1.0"),
            IpAddressMasked = "198.51.100.0",
            IssuedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            LastActivityAtUtc = DateTimeOffset.UtcNow.AddMinutes(-30),
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddHours(1)
        });
        await harness.DbContext.SaveChangesAsync();
        var highRiskContext = new LoginClientContext(
            "203.0.113.10",
            "New-Agent/2.0",
            DeviceFingerprint: null,
            Guid.NewGuid());
        harness.ActivateHttpContext();
        var login = await harness.AuthenticationService.LoginAsync(
            LoginRequest(user.Email!),
            highRiskContext);
        var challenge = Assert.IsType<MfaChallengeResponse>(
            Assert.IsType<LoginResponse>(login.Value).MfaChallenge);
        var code = await GenerateAuthenticatorCodeAsync(
            harness.UserManager,
            user);

        harness.ActivateHttpContext();
        var verified = await harness.AuthenticationService
            .VerifyMfaChallengeAsync(
                new VerifyMfaChallengeRequest
                {
                    ChallengeToken = challenge.ChallengeToken,
                    Code = code,
                    Method = "authenticator"
                },
                highRiskContext);

        Assert.Equal("High", challenge.RiskLevel);
        Assert.True(verified.Succeeded);
        Assert.Contains(
            harness.LogMessages,
            message => message.Contains(
                "HighRiskSession",
                StringComparison.Ordinal));
    }

    private static LoginRequest LoginRequest(
        string email,
        bool rememberMe = false)
    {
        return new LoginRequest
        {
            Email = email,
            Password = ValidPassword,
            RememberMe = rememberMe,
            DeviceName = "security-test"
        };
    }

    private static LoginClientContext ClientContext()
    {
        return new LoginClientContext(
            "203.0.113.10",
            "InterSanCarlos-Security-Test/1.0",
            "device-security-test",
            Guid.NewGuid());
    }

    private static async Task<string> GenerateAuthenticatorCodeAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user)
    {
        var encodedKey = await userManager.GetAuthenticatorKeyAsync(user)
            ?? throw new InvalidOperationException(
                "El usuario de prueba no tiene clave de autenticador.");
        var key = DecodeBase32(encodedKey);
        var counter = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        Span<byte> counterBytes = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(counterBytes, counter);
        var hash = HMACSHA1.HashData(key, counterBytes);
        var offset = hash[^1] & 0x0f;
        var binaryCode =
            ((hash[offset] & 0x7f) << 24) |
            ((hash[offset + 1] & 0xff) << 16) |
            ((hash[offset + 2] & 0xff) << 8) |
            (hash[offset + 3] & 0xff);

        return (binaryCode % 1_000_000).ToString("D6");
    }

    private static byte[] DecodeBase32(string encoded)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var normalized = encoded
            .Replace("=", string.Empty, StringComparison.Ordinal)
            .ToUpperInvariant();
        var output = new List<byte>();
        var buffer = 0;
        var bitsInBuffer = 0;

        foreach (var character in normalized)
        {
            var value = alphabet.IndexOf(character);

            if (value < 0)
            {
                throw new FormatException("Clave Base32 invalida.");
            }

            buffer = (buffer << 5) | value;
            bitsInBuffer += 5;

            if (bitsInBuffer < 8)
            {
                continue;
            }

            bitsInBuffer -= 8;
            output.Add((byte)(buffer >> bitsInBuffer));
            buffer &= (1 << bitsInBuffer) - 1;
        }

        return output.ToArray();
    }

    private static string Sha256(string value)
    {
        return Convert.ToHexString(SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(value)));
    }

    private sealed class AuthenticationHarness : IAsyncDisposable
    {
        private readonly ServiceProvider _serviceProvider;
        private readonly AsyncServiceScope _scope;
        private readonly CapturingLoggerProvider _loggerProvider;

        private AuthenticationHarness(
            ServiceProvider serviceProvider,
            AsyncServiceScope scope,
            DefaultHttpContext httpContext,
            CapturingLoggerProvider loggerProvider)
        {
            _serviceProvider = serviceProvider;
            _scope = scope;
            _loggerProvider = loggerProvider;
            HttpContext = httpContext;
            DbContext = scope.ServiceProvider
                .GetRequiredService<InterSanCarlosDbContext>();
            AuthenticationService = scope.ServiceProvider
                .GetRequiredService<AuthenticationServiceContract>();
            ApplicationSessionService = scope.ServiceProvider
                .GetRequiredService<ApplicationSessionService>();
            AdministrationService = scope.ServiceProvider
                .GetRequiredService<IAdministrationService>();
        }

        public InterSanCarlosDbContext DbContext { get; }

        public AuthenticationServiceContract AuthenticationService { get; }

        public ApplicationSessionService ApplicationSessionService { get; }

        public IAdministrationService AdministrationService { get; }

        public UserManager<ApplicationUser> UserManager =>
            _scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

        public DefaultHttpContext HttpContext { get; }

        public IReadOnlyCollection<string> LogMessages =>
            _loggerProvider.Messages;

        public void ActivateHttpContext()
        {
            _scope.ServiceProvider
                .GetRequiredService<IHttpContextAccessor>()
                .HttpContext = HttpContext;
        }

        public static async Task<AuthenticationHarness> CreateAsync()
        {
            var services = new ServiceCollection();
            var loggerProvider = new CapturingLoggerProvider();
            services.AddLogging(builder =>
            {
                builder.SetMinimumLevel(LogLevel.Warning);
                builder.AddProvider(loggerProvider);
            });
            services.AddHttpContextAccessor();
            services.AddDbContext<InterSanCarlosDbContext>(options =>
                options.UseInMemoryDatabase(Guid.NewGuid().ToString()));

            var authentication = services.AddAuthentication(
                IdentityConstants.ApplicationScheme);
            authentication.AddIdentityCookies();
            services
                .AddIdentityCore<ApplicationUser>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    options.SignIn.RequireConfirmedEmail = true;
                    options.Password.RequiredLength = 12;
                })
                .AddRoles<ApplicationRole>()
                .AddEntityFrameworkStores<InterSanCarlosDbContext>()
                .AddSignInManager()
                .AddDefaultTokenProviders();

            services.Configure<AuthenticationSessionOptions>(options =>
            {
                options.SessionDurationHours = 8;
                options.PrivilegedSessionDurationHours = 4;
                options.PersistentSessionDays = 30;
                options.AllowPersistentPrivilegedSessions = false;
                options.MaxActiveSessionsPerUser = 10;
            });
            services.Configure<MfaPolicyOptions>(options =>
            {
                options.RequireMfaForHighRiskSessions = true;
                options.RequiredRoles =
                [
                    SystemRoles.SuperAdmin,
                    SystemRoles.AdminClub,
                    SystemRoles.MedicalStaff
                ];
                options.RecoveryCodeCount = 10;
                options.ChallengeDurationMinutes = 5;
                options.MaximumChallengeAttempts = 5;
            });
            services.Configure<LocalRegistrationOptions>(options =>
                options.PublicBaseUrl = "https://www.intersancarlos.com");
            services.Configure<ExternalAuthenticationOptions>(options =>
                options.FrontendBaseUrl = "https://www.intersancarlos.com");

            services.AddSingleton<IAccountEmailSender, NullEmailSender>();
            services.AddScoped<AuditLogService>();
            services.AddScoped<IAdministrationService, AdministrationService>();
            services.AddScoped<ApplicationSessionService>();
            services.AddScoped<
                AuthenticationServiceContract,
                AuthenticationServiceImplementation>();

            var provider = services.BuildServiceProvider();
            var scope = provider.CreateAsyncScope();
            var httpContext = new DefaultHttpContext
            {
                RequestServices = scope.ServiceProvider
            };
            httpContext.Request.Scheme = "https";
            httpContext.Request.Host = new HostString(
                "www.intersancarlos.com");
            httpContext.Response.Body = new MemoryStream();
            scope.ServiceProvider
                .GetRequiredService<IHttpContextAccessor>()
                .HttpContext = httpContext;

            var harness = new AuthenticationHarness(
                provider,
                scope,
                httpContext,
                loggerProvider);
            await harness.DbContext.Database.EnsureCreatedAsync();
            return harness;
        }

        public async Task<ApplicationUser> CreateUserAsync(
            string roleName,
            bool twoFactorEnabled)
        {
            var roleManager = _scope.ServiceProvider
                .GetRequiredService<RoleManager<ApplicationRole>>();
            var userManager = _scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();
            var role = new ApplicationRole
            {
                Id = Guid.NewGuid(),
                Name = roleName,
                IsActive = true
            };
            Assert.True((await roleManager.CreateAsync(role)).Succeeded);

            var person = new Person
            {
                PersonId = Guid.NewGuid(),
                FirstName = "Security",
                LastName1 = "Test",
                Identification = Guid.NewGuid().ToString("N"),
                IdentificationNormalized = Guid.NewGuid().ToString("N"),
                Email = $"security-{Guid.NewGuid():N}@example.test",
                IsActive = true,
                IsDeleted = false
            };
            DbContext.People.Add(person);
            await DbContext.SaveChangesAsync();

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                PersonId = person.PersonId,
                Person = person,
                UserName = person.Email,
                Email = person.Email,
                EmailConfirmed = true,
                IsActive = true,
                LockoutEnabled = true
            };
            Assert.True((await userManager.CreateAsync(
                user,
                ValidPassword)).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(
                user,
                roleName)).Succeeded);

            if (twoFactorEnabled)
            {
                Assert.True((await userManager.ResetAuthenticatorKeyAsync(
                    user)).Succeeded);
                Assert.True((await userManager.SetTwoFactorEnabledAsync(
                    user,
                    true)).Succeeded);
            }

            return user;
        }

        public async Task EnsureRoleAsync(string roleName)
        {
            var roleManager = _scope.ServiceProvider
                .GetRequiredService<RoleManager<ApplicationRole>>();

            if (await roleManager.RoleExistsAsync(roleName))
            {
                return;
            }

            Assert.True((await roleManager.CreateAsync(new ApplicationRole
            {
                Id = Guid.NewGuid(),
                Name = roleName,
                IsActive = true
            })).Succeeded);
        }

        public async ValueTask DisposeAsync()
        {
            await _scope.DisposeAsync();
            await _serviceProvider.DisposeAsync();
        }
    }

    private sealed class NullEmailSender : IAccountEmailSender
    {
        public Task SendEmailConfirmationAsync(
            string recipientEmail,
            string recipientName,
            string confirmationUrl,
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task SendPasswordResetAsync(
            string recipientEmail,
            string recipientName,
            string resetUrl,
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> _messages = new();

        public IReadOnlyCollection<string> Messages => _messages.ToArray();

        public ILogger CreateLogger(string categoryName)
        {
            return new CapturingLogger(_messages);
        }

        public void Dispose()
        {
        }

        private sealed class CapturingLogger : ILogger
        {
            private readonly ConcurrentQueue<string> _messages;

            public CapturingLogger(ConcurrentQueue<string> messages)
            {
                _messages = messages;
            }

            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return logLevel >= LogLevel.Warning;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (IsEnabled(logLevel))
                {
                    _messages.Enqueue(formatter(state, exception));
                }
            }
        }
    }
}
