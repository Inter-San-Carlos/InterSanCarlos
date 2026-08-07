namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record RecoveryCodesResponse(
    IReadOnlyCollection<string> RecoveryCodes);
