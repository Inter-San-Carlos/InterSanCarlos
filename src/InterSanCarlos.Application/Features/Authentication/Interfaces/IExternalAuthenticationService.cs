using System.Security.Claims;
using InterSanCarlos.Application.Features.Authentication.Models;

namespace InterSanCarlos.Application.Features.Authentication.Interfaces;

public interface IExternalAuthenticationService
{
    Task<IReadOnlyCollection<ExternalAuthenticationProviderResponse>>
        GetProvidersAsync(
            CancellationToken cancellationToken = default);

    Task<bool> IsProviderEnabledAsync(
        string provider,
        CancellationToken cancellationToken = default);

    Task<ExternalAuthenticationResult> HandleLoginCallbackAsync(
        string provider,
        bool rememberMe,
        string? deviceName,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<ExternalAuthenticationResult> HandleLinkCallbackAsync(
        string provider,
        Guid userId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ExternalLoginResponse>> GetExternalLoginsAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default);

    Task<bool> UnlinkExternalLoginAsync(
        ClaimsPrincipal principal,
        string provider,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);
}
