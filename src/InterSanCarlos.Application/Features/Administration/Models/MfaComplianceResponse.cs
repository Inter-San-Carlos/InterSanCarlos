namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed record MfaComplianceResponse(
    Guid UserId,
    string Email,
    string FullName,
    bool IsActive,
    bool TwoFactorEnabled,
    bool IsCompliant,
    IReadOnlyCollection<string> PrivilegedRoles);
