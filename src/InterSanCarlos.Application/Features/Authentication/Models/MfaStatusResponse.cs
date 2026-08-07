namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record MfaStatusResponse(
    bool TwoFactorEnabled,
    bool HasAuthenticator,
    int RecoveryCodesRemaining);
