using System.Net;
using System.Security.Claims;
using InterSanCarlos.Application.Features.Authentication.Interfaces;
using InterSanCarlos.Application.Features.Authentication.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InterSanCarlos.Api.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController : ControllerBase
{
    private const string DeviceFingerprintHeader = "X-Device-Fingerprint";
    private const string CorrelationIdHeader = "X-Correlation-ID";

    private readonly IAuthenticationService _authenticationService;
    private readonly IAntiforgery _antiforgery;

    public AuthController(
        IAuthenticationService authenticationService,
        IAntiforgery antiforgery)
    {
        _authenticationService = authenticationService;
        _antiforgery = antiforgery;
    }

    [AllowAnonymous]
    [HttpGet("csrf-token")]
    public ActionResult GetCsrfToken()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);

        Response.Headers["Cache-Control"] = "no-store, no-cache";
        Response.Headers["Pragma"] = "no-cache";

        return Ok(new
        {
            token = tokens.RequestToken,
            headerName = "X-CSRF-TOKEN"
        });
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService.LoginAsync(
            request,
            BuildClientContext(),
            cancellationToken);

        if (result.Succeeded && result.Value is not null)
        {
            return Ok(result.Value);
        }

        if (result.Outcome == AuthenticationOutcome.RequiresTwoFactor &&
            result.Value is not null)
        {
            return Accepted(result.Value);
        }

        return result.Outcome switch
        {
            AuthenticationOutcome.LockedOut => Problem(
                statusCode: StatusCodes.Status423Locked,
                title: "Cuenta bloqueada",
                detail: result.Message),

            AuthenticationOutcome.EmailNotConfirmed => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Correo pendiente de verificacion",
                detail: result.Message),

            AuthenticationOutcome.Inactive or
            AuthenticationOutcome.NotAllowed => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Acceso no permitido",
                detail: result.Message),

            AuthenticationOutcome.RequiresTwoFactor => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Segundo factor requerido",
                detail: result.Message),

            AuthenticationOutcome.MfaEnrollmentRequired => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Enrolamiento MFA requerido",
                detail: result.Message),

            _ => Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Credenciales inválidas",
                detail: result.Message)
        };
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-mfa")]
    [ValidateAntiForgeryToken]
    [HttpPost("mfa/challenge/verify")]
    public async Task<ActionResult<LoginResponse>> VerifyMfaChallenge(
        [FromBody] VerifyMfaChallengeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService.VerifyMfaChallengeAsync(
            request,
            BuildClientContext(),
            cancellationToken);

        if (result.Succeeded && result.Value is not null)
        {
            return Ok(result.Value);
        }

        return Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Desafio MFA rechazado",
            detail: result.Message);
    }

    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [HttpPost("register")]
    public async Task<ActionResult<RegistrationResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService.RegisterAsync(
            request,
            BuildClientContext(),
            cancellationToken);

        if (result.Succeeded && result.Value is not null)
        {
            return Ok(result.Value);
        }

        return result.Outcome switch
        {
            AuthenticationOutcome.EmailAlreadyInUse or
            AuthenticationOutcome.IdentificationAlreadyInUse => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "No fue posible completar el registro",
                detail: result.Message),

            _ => Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "No fue posible completar el registro",
                detail: result.Message)
        };
    }

    [AllowAnonymous]
    [HttpGet("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(
        [FromQuery] Guid userId,
        [FromQuery] string code,
        CancellationToken cancellationToken)
    {
        ApplySensitiveResponseHeaders();

        var result = await _authenticationService.ConfirmEmailAsync(
            userId,
            code,
            BuildClientContext(),
            cancellationToken);

        if (result.Succeeded && result.Value is not null)
        {
            var title = result.Value.AlreadyConfirmed
                ? "Correo ya verificado"
                : "Correo verificado";
            var message = result.Value.AlreadyConfirmed
                ? "Este correo ya habia sido confirmado. Ya puedes iniciar sesion."
                : "La cuenta fue verificada correctamente. Ya puedes iniciar sesion.";

            return BuildEmailConfirmationPage(
                StatusCodes.Status200OK,
                title,
                message);
        }

        var failureStatus = result.Outcome == AuthenticationOutcome.NotFound
            ? StatusCodes.Status404NotFound
            : StatusCodes.Status400BadRequest;

        return BuildEmailConfirmationPage(
            failureStatus,
            "No fue posible verificar el correo",
            result.Message);
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-forgot-password")]
    [ValidateAntiForgeryToken]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _authenticationService.ForgotPasswordAsync(
                request,
                BuildClientContext(),
                cancellationToken);

            return Accepted(new
            {
                message =
                    "Si la cuenta existe y esta habilitada, se enviara un enlace de restablecimiento."
            });
        }
        catch (InvalidOperationException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "No fue posible iniciar la recuperacion",
                detail: exception.Message);
        }
    }

    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService.ResetPasswordAsync(
            request,
            BuildClientContext(),
            cancellationToken);

        if (result.Succeeded)
        {
            return NoContent();
        }

        return result.Outcome switch
        {
            AuthenticationOutcome.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Cuenta no encontrada",
                detail: result.Message),

            AuthenticationOutcome.Inactive => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Cuenta no disponible",
                detail: result.Message),

            _ => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "No fue posible restablecer la contrasena",
                detail: result.Message)
        };
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        CancellationToken cancellationToken)
    {
        await _authenticationService.LogoutAsync(
            User,
            BuildClientContext(),
            cancellationToken);

        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserResponse>> Me(
        CancellationToken cancellationToken)
    {
        var currentUser = await _authenticationService.GetCurrentUserAsync(
            User,
            cancellationToken);

        return currentUser is null
            ? Unauthorized()
            : Ok(currentUser);
    }

    [Authorize]
    [HttpGet("mfa/status")]
    public async Task<ActionResult<MfaStatusResponse>> GetMfaStatus(
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _authenticationService.GetMfaStatusAsync(
                GetRequiredUserId(),
                cancellationToken);

            return Ok(result);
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

    [Authorize]
    [ValidateAntiForgeryToken]
    [HttpPost("mfa/authenticator/setup")]
    public async Task<ActionResult<AuthenticatorSetupResponse>>
        SetupAuthenticator(CancellationToken cancellationToken)
    {
        try
        {
            var result =
                await _authenticationService.BeginAuthenticatorSetupAsync(
                    GetRequiredUserId(),
                    cancellationToken);

            ApplySensitiveResponseHeaders();
            return Ok(result);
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

    [Authorize]
    [ValidateAntiForgeryToken]
    [HttpPost("mfa/authenticator/enable")]
    public async Task<ActionResult<RecoveryCodesResponse>>
        EnableAuthenticator(
            [FromBody] EnableAuthenticatorRequest request,
            CancellationToken cancellationToken)
    {
        try
        {
            var result =
                await _authenticationService.EnableAuthenticatorAsync(
                    GetRequiredUserId(),
                    request.Code,
                    cancellationToken);

            ApplySensitiveResponseHeaders();
            return Ok(result);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Codigo invalido",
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

    [Authorize]
    [ValidateAntiForgeryToken]
    [HttpPost("mfa/recovery-codes/regenerate")]
    public async Task<ActionResult<RecoveryCodesResponse>>
        RegenerateRecoveryCodes(CancellationToken cancellationToken)
    {
        try
        {
            var result =
                await _authenticationService.RegenerateRecoveryCodesAsync(
                    GetRequiredUserId(),
                    cancellationToken);

            ApplySensitiveResponseHeaders();
            return Ok(result);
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

    [Authorize]
    [HttpGet("sessions")]
    public async Task<ActionResult<IReadOnlyCollection<UserSessionResponse>>>
        GetSessions(CancellationToken cancellationToken)
    {
        var sessions = await _authenticationService.GetSessionsAsync(
            User,
            cancellationToken);

        return Ok(sessions);
    }

    [Authorize]
    [HttpDelete("sessions/{sessionId:guid}")]
    public async Task<IActionResult> RevokeSession(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var revoked = await _authenticationService.RevokeSessionAsync(
            User,
            sessionId,
            BuildClientContext(),
            cancellationToken);

        return revoked ? NoContent() : NotFound();
    }

    [Authorize]
    [HttpDelete("sessions/others")]
    public async Task<ActionResult> RevokeOtherSessions(
        CancellationToken cancellationToken)
    {
        var revokedSessions =
            await _authenticationService.RevokeOtherSessionsAsync(
                User,
                BuildClientContext(),
                cancellationToken);

        return Ok(new { revokedSessions });
    }

    private LoginClientContext BuildClientContext()
    {
        var correlationId = ResolveCorrelationId();
        Response.Headers[CorrelationIdHeader] = correlationId.ToString();

        return new LoginClientContext(
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers["User-Agent"].ToString(),
            Request.Headers[DeviceFingerprintHeader].ToString(),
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

    private void ApplySensitiveResponseHeaders()
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";
    }

    private static ContentResult BuildEmailConfirmationPage(
        int statusCode,
        string title,
        string message)
    {
        var safeTitle = WebUtility.HtmlEncode(title);
        var safeMessage = WebUtility.HtmlEncode(message);

        var html =
            "<!doctype html>" +
            "<html lang=\"es\"><head><meta charset=\"utf-8\">" +
            "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">" +
            "<title>Inter San Carlos</title></head>" +
            "<body style=\"margin:0;font-family:Segoe UI,Arial,sans-serif;" +
            "background:#f5f3ec;color:#102018;display:grid;min-height:100vh;" +
            "place-items:center;padding:24px;\">" +
            "<main style=\"width:min(100%,560px);background:#ffffff;border-radius:24px;" +
            "padding:32px;border:1px solid rgba(0,67,0,.12);box-shadow:0 24px 64px rgba(16,32,24,.14);\">" +
            "<p style=\"margin:0 0 12px;color:#9e6a17;font-weight:700;letter-spacing:.12em;" +
            "text-transform:uppercase;\">Inter San Carlos</p>" +
            $"<h1 style=\"margin:0 0 12px;font-size:2rem;line-height:1;\">{safeTitle}</h1>" +
            $"<p style=\"margin:0;color:#42534a;line-height:1.6;\">{safeMessage}</p>" +
            "</main></body></html>";

        return new ContentResult
        {
            StatusCode = statusCode,
            ContentType = "text/html; charset=utf-8",
            Content = html
        };
    }
}
