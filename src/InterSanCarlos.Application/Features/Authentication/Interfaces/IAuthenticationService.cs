using System.Security.Claims;
using InterSanCarlos.Application.Features.Authentication.Models;

namespace InterSanCarlos.Application.Features.Authentication.Interfaces;

public interface IAuthenticationService
{
    Task<AuthenticationResult<LoginResponse>> LoginAsync(
        LoginRequest request,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<AuthenticationResult<LoginResponse>> VerifyMfaChallengeAsync(
        VerifyMfaChallengeRequest request,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<AuthenticationResult<RegistrationResponse>> RegisterAsync(
        RegisterRequest request,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task ForgotPasswordAsync(
        ForgotPasswordRequest request,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<AuthenticationResult<PasswordResetResponse>> ResetPasswordAsync(
        ResetPasswordRequest request,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<AuthenticationResult<EmailConfirmationResponse>> ConfirmEmailAsync(
        Guid userId,
        string code,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<CurrentUserResponse?> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default);

    Task<MfaStatusResponse> GetMfaStatusAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<AuthenticatorSetupResponse> BeginAuthenticatorSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<RecoveryCodesResponse> EnableAuthenticatorAsync(
        Guid userId,
        string code,
        CancellationToken cancellationToken = default);

    Task<RecoveryCodesResponse> RegenerateRecoveryCodesAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task DisableAuthenticatorAsync(
        Guid userId,
        string currentPassword,
        string code,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<UserSessionResponse>> GetSessionsAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default);

    Task<bool> LogoutAsync(
        ClaimsPrincipal principal,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<bool> RevokeSessionAsync(
        ClaimsPrincipal principal,
        Guid sessionId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<int> RevokeOtherSessionsAsync(
        ClaimsPrincipal principal,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);
}
