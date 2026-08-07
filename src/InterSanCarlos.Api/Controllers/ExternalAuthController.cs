using System.Globalization;
using System.Security.Claims;
using InterSanCarlos.Application.Features.Authentication.Interfaces;
using InterSanCarlos.Application.Features.Authentication.Models;
using InterSanCarlos.Infrastructure.Authentication;
using InterSanCarlos.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace InterSanCarlos.Api.Controllers;

[ApiController]
[Route("api/auth/external")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ExternalAuthController : ControllerBase
{
    private const string DeviceFingerprintHeader = "X-Device-Fingerprint";
    private const string CorrelationIdHeader = "X-Correlation-ID";

    private readonly IExternalAuthenticationService
        _externalAuthenticationService;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ExternalAuthenticationOptions _options;

    public ExternalAuthController(
        IExternalAuthenticationService externalAuthenticationService,
        SignInManager<ApplicationUser> signInManager,
        IOptions<ExternalAuthenticationOptions> options)
    {
        _externalAuthenticationService = externalAuthenticationService;
        _signInManager = signInManager;
        _options = options.Value;
    }

    [AllowAnonymous]
    [HttpGet("providers")]
    public async Task<ActionResult<IReadOnlyCollection<
        ExternalAuthenticationProviderResponse>>> GetProviders(
            CancellationToken cancellationToken)
    {
        var providers = await _externalAuthenticationService.GetProvidersAsync(
            cancellationToken);

        return Ok(providers);
    }

    [AllowAnonymous]
    [HttpGet("{provider}/start")]
    public async Task<IActionResult> Start(
        string provider,
        [FromQuery] bool rememberMe = false,
        [FromQuery] string? deviceName = null,
        [FromQuery] string? deviceFingerprint = null,
        [FromQuery] string? intent = null,
        CancellationToken cancellationToken = default)
    {
        if (!await _externalAuthenticationService.IsProviderEnabledAsync(
                provider,
                cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Proveedor no disponible",
                detail: "El proveedor externo solicitado no esta habilitado.");
        }

        if (!ExternalAuthenticationProviders.TryResolve(
                provider,
                out var definition))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Proveedor no compatible",
                detail: "El proveedor externo solicitado no es compatible.");
        }

        var correlationId = ResolveCorrelationId();
        Response.Headers[CorrelationIdHeader] = correlationId.ToString();

        var redirectUrl = Url.ActionLink(
            nameof(Callback),
            values: new { provider = definition.Scheme });

        if (string.IsNullOrWhiteSpace(redirectUrl))
        {
            throw new InvalidOperationException(
                "No fue posible generar la URL de callback externo.");
        }

        var properties =
            _signInManager.ConfigureExternalAuthenticationProperties(
                definition.Scheme,
                redirectUrl);

        properties.Items[ExternalAuthenticationPropertyKeys.Provider] =
            definition.Scheme;
        properties.Items[ExternalAuthenticationPropertyKeys.Flow] =
            ExternalAuthenticationPropertyKeys.LoginFlow;
        properties.Items[ExternalAuthenticationPropertyKeys.Intent] =
            NormalizeIntent(intent);
        properties.Items[ExternalAuthenticationPropertyKeys.RememberMe] =
            rememberMe.ToString(CultureInfo.InvariantCulture);
        properties.Items[ExternalAuthenticationPropertyKeys.DeviceName] =
            deviceName?.Trim() ?? string.Empty;
        properties.Items[ExternalAuthenticationPropertyKeys.DeviceFingerprint] =
            NormalizeOptional(
                deviceFingerprint ??
                Request.Headers[DeviceFingerprintHeader].ToString())
            ?? string.Empty;
        properties.Items[ExternalAuthenticationPropertyKeys.CorrelationId] =
            correlationId.ToString();

        return Challenge(properties, definition.Scheme);
    }

    [Authorize]
    [ValidateAntiForgeryToken]
    [HttpPost("{provider}/link")]
    public async Task<IActionResult> Link(
        string provider,
        CancellationToken cancellationToken)
    {
        if (!await _externalAuthenticationService.IsProviderEnabledAsync(
                provider,
                cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Proveedor no disponible",
                detail: "El proveedor externo solicitado no esta habilitado.");
        }

        if (!ExternalAuthenticationProviders.TryResolve(
                provider,
                out var definition))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Proveedor no compatible",
                detail: "El proveedor externo solicitado no es compatible.");
        }

        var userId = GetRequiredUserId();
        var correlationId = ResolveCorrelationId();
        Response.Headers[CorrelationIdHeader] = correlationId.ToString();

        var redirectUrl = Url.ActionLink(
            nameof(Callback),
            values: new { provider = definition.Scheme });

        if (string.IsNullOrWhiteSpace(redirectUrl))
        {
            throw new InvalidOperationException(
                "No fue posible generar la URL de callback externo.");
        }

        var properties =
            _signInManager.ConfigureExternalAuthenticationProperties(
                definition.Scheme,
                redirectUrl,
                userId.ToString());

        properties.Items[ExternalAuthenticationPropertyKeys.Provider] =
            definition.Scheme;
        properties.Items[ExternalAuthenticationPropertyKeys.Flow] =
            ExternalAuthenticationPropertyKeys.LinkFlow;
        properties.Items[ExternalAuthenticationPropertyKeys.LinkUserId] =
            userId.ToString();
        properties.Items[ExternalAuthenticationPropertyKeys.DeviceFingerprint] =
            NormalizeOptional(
                Request.Headers[DeviceFingerprintHeader].ToString())
            ?? string.Empty;
        properties.Items[ExternalAuthenticationPropertyKeys.CorrelationId] =
            correlationId.ToString();

        return Challenge(properties, definition.Scheme);
    }

    [AllowAnonymous]
    [HttpGet("callback")]
    public async Task<IActionResult> Callback(
        [FromQuery] string? provider,
        [FromQuery] string? remoteError,
        CancellationToken cancellationToken)
    {
        ApplySensitiveResponseHeaders();

        var externalResult = await HttpContext.AuthenticateAsync(
            IdentityConstants.ExternalScheme);
        var properties = externalResult.Properties;
        var flow = ReadItem(
                       properties?.Items,
                       ExternalAuthenticationPropertyKeys.Flow) ??
                   ExternalAuthenticationPropertyKeys.LoginFlow;
        var intent = NormalizeIntent(ReadItem(
            properties?.Items,
            ExternalAuthenticationPropertyKeys.Intent));
        var isLinkFlow = string.Equals(
            flow,
            ExternalAuthenticationPropertyKeys.LinkFlow,
            StringComparison.Ordinal);
        var requestedProvider =
            ReadItem(
                properties?.Items,
                ExternalAuthenticationPropertyKeys.Provider) ??
            NormalizeOptional(provider);

        if (!ExternalAuthenticationProviders.TryResolve(
                requestedProvider,
                out var definition))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Proveedor no compatible",
                detail: "El proveedor externo solicitado no es compatible.");
        }

        if (!await _externalAuthenticationService.IsProviderEnabledAsync(
                definition.Scheme,
                cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Proveedor no disponible",
                detail: "El proveedor externo solicitado no esta habilitado.");
        }

        if (!string.IsNullOrWhiteSpace(remoteError))
        {
            return BuildCallbackFailure(
                definition.Scheme,
                ExternalAuthenticationOutcome.ExternalIdentityUnavailable,
                $"El proveedor devolvio un error: {remoteError}.",
                isLinkFlow,
                intent);
        }

        try
        {
            var correlationId =
                ParseCorrelationId(properties?.Items);
            var deviceFingerprint =
                ReadItem(
                    properties?.Items,
                    ExternalAuthenticationPropertyKeys.DeviceFingerprint);
            var deviceName =
                ReadItem(
                    properties?.Items,
                    ExternalAuthenticationPropertyKeys.DeviceName);
            var rememberMe =
                ParseRememberMe(properties?.Items);

            var clientContext = BuildClientContext(
                correlationId,
                deviceFingerprint);

            ExternalAuthenticationResult result;

            if (string.Equals(
                    flow,
                    ExternalAuthenticationPropertyKeys.LinkFlow,
                    StringComparison.Ordinal))
            {
                var linkUserId = ParseRequiredGuid(
                    properties?.Items,
                    ExternalAuthenticationPropertyKeys.LinkUserId);

                if (linkUserId is null)
                {
                    return BuildCallbackFailure(
                        definition.Scheme,
                        ExternalAuthenticationOutcome.InvalidLinkState,
                        "No fue posible validar la vinculacion del proveedor externo.",
                        isLinkFlow: true,
                        intent);
                }

                result =
                    await _externalAuthenticationService.HandleLinkCallbackAsync(
                        definition.Scheme,
                        linkUserId.Value,
                        clientContext,
                        cancellationToken);
            }
            else
            {
                result =
                    await _externalAuthenticationService.HandleLoginCallbackAsync(
                        definition.Scheme,
                        rememberMe,
                        deviceName,
                        clientContext,
                        cancellationToken);
            }

            return BuildCallbackResponse(result, intent);
        }
        finally
        {
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        }
    }

    [Authorize]
    [HttpGet("logins")]
    public async Task<ActionResult<IReadOnlyCollection<ExternalLoginResponse>>>
        GetLinkedLogins(CancellationToken cancellationToken)
    {
        var logins = await _externalAuthenticationService.GetExternalLoginsAsync(
            User,
            cancellationToken);

        return Ok(logins);
    }

    [Authorize]
    [ValidateAntiForgeryToken]
    [HttpDelete("{provider}/unlink")]
    public async Task<IActionResult> Unlink(
        string provider,
        CancellationToken cancellationToken)
    {
        try
        {
            var removed =
                await _externalAuthenticationService.UnlinkExternalLoginAsync(
                    User,
                    provider,
                    BuildClientContext(
                        ResolveCorrelationId(),
                        Request.Headers[DeviceFingerprintHeader].ToString()),
                    cancellationToken);

            return removed ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Acceso no autorizado",
                detail: exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Operacion invalida",
                detail: exception.Message);
        }
    }

    private IActionResult BuildCallbackResponse(
        ExternalAuthenticationResult result,
        string intent)
    {
        if (result.Succeeded)
        {
            var successUrl = BuildFrontendUrl(_options.SuccessPath);

            if (!string.IsNullOrWhiteSpace(successUrl))
            {
                var parameters = new Dictionary<string, string?>
                {
                    ["status"] = "success",
                    ["provider"] = result.Provider,
                    ["flow"] = result.IsLinkFlow ? "link" : "login",
                    ["intent"] = intent,
                    ["created"] = result.CreatedUser
                        ? "true"
                        : "false"
                };

                return Redirect(QueryHelpers.AddQueryString(
                    successUrl,
                    parameters));
            }

            return result.IsLinkFlow
                ? LocalRedirect("/api/auth/external/logins")
                : LocalRedirect("/api/auth/me");
        }

        return BuildCallbackFailure(
            result.Provider,
            result.Outcome,
            result.Message,
            result.IsLinkFlow,
            intent);
    }

    private IActionResult BuildCallbackFailure(
        string provider,
        ExternalAuthenticationOutcome outcome,
        string message,
        bool isLinkFlow,
        string intent)
    {
        var failureUrl = BuildFrontendUrl(_options.FailurePath);

        if (!string.IsNullOrWhiteSpace(failureUrl))
        {
            var parameters = new Dictionary<string, string?>
            {
                ["status"] = "error",
                ["provider"] = provider,
                ["flow"] = isLinkFlow ? "link" : "login",
                ["intent"] = intent,
                ["error"] = outcome.ToString()
            };

            return Redirect(QueryHelpers.AddQueryString(
                failureUrl,
                parameters));
        }

        return Problem(
            statusCode: outcome switch
            {
                ExternalAuthenticationOutcome.ProviderNotEnabled =>
                    StatusCodes.Status404NotFound,
                ExternalAuthenticationOutcome.ProviderMismatch =>
                    StatusCodes.Status400BadRequest,
                ExternalAuthenticationOutcome.EmailMissing =>
                    StatusCodes.Status400BadRequest,
                ExternalAuthenticationOutcome.ExistingEmailConflict =>
                    StatusCodes.Status409Conflict,
                ExternalAuthenticationOutcome.UserInactive =>
                    StatusCodes.Status403Forbidden,
                ExternalAuthenticationOutcome.LinkConflict =>
                    StatusCodes.Status409Conflict,
                ExternalAuthenticationOutcome.AutoProvisioningDisabled =>
                    StatusCodes.Status403Forbidden,
                ExternalAuthenticationOutcome.MfaRequired =>
                    StatusCodes.Status403Forbidden,
                _ => StatusCodes.Status401Unauthorized
            },
            title: "No fue posible completar la autenticacion externa",
            detail: message);
    }

    private LoginClientContext BuildClientContext(
        Guid correlationId,
        string? deviceFingerprint)
    {
        Response.Headers[CorrelationIdHeader] = correlationId.ToString();

        return new LoginClientContext(
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers["User-Agent"].ToString(),
            NormalizeOptional(deviceFingerprint),
            correlationId);
    }

    private Guid ResolveCorrelationId()
    {
        return Request.Headers.TryGetValue(
                   CorrelationIdHeader,
                   out var value) &&
               Guid.TryParse(value.ToString(), out var correlationId)
            ? correlationId
            : Guid.NewGuid();
    }

    private Guid GetRequiredUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(value, out var userId))
        {
            throw new UnauthorizedAccessException(
                "La identidad autenticada no contiene un usuario valido.");
        }

        return userId;
    }

    private static Guid ParseCorrelationId(
        IDictionary<string, string?>? items)
    {
        var value = ReadItem(
            items,
            ExternalAuthenticationPropertyKeys.CorrelationId);

        return Guid.TryParse(value, out var correlationId)
            ? correlationId
            : Guid.NewGuid();
    }

    private static Guid? ParseRequiredGuid(
        IDictionary<string, string?>? items,
        string key)
    {
        var value = ReadItem(items, key);

        return Guid.TryParse(value, out var parsed)
            ? parsed
            : null;
    }

    private static bool ParseRememberMe(
        IDictionary<string, string?>? items)
    {
        var value = ReadItem(
            items,
            ExternalAuthenticationPropertyKeys.RememberMe);

        return bool.TryParse(value, out var rememberMe) &&
               rememberMe;
    }

    private static string? ReadItem(
        IDictionary<string, string?>? items,
        string key)
    {
        return items is not null &&
               items.TryGetValue(key, out var value)
            ? NormalizeOptional(value)
            : null;
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static string NormalizeIntent(string? value)
    {
        return string.Equals(
            NormalizeOptional(value),
            ExternalAuthenticationPropertyKeys.RegisterIntent,
            StringComparison.OrdinalIgnoreCase)
            ? ExternalAuthenticationPropertyKeys.RegisterIntent
            : ExternalAuthenticationPropertyKeys.LoginIntent;
    }

    private string? BuildFrontendUrl(string? path)
    {
        if (string.IsNullOrWhiteSpace(_options.FrontendBaseUrl))
        {
            return null;
        }

        if (!Uri.TryCreate(
                _options.FrontendBaseUrl,
                UriKind.Absolute,
                out var frontendBaseUri))
        {
            throw new InvalidOperationException(
                "ExternalAuthentication:FrontendBaseUrl no es una URL absoluta valida.");
        }

        var normalizedPath = string.IsNullOrWhiteSpace(path)
            ? "/"
            : path.Trim();

        if (!normalizedPath.StartsWith('/'))
        {
            normalizedPath = "/" + normalizedPath;
        }

        return new Uri(frontendBaseUri, normalizedPath).ToString();
    }

    private void ApplySensitiveResponseHeaders()
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";
    }
}
