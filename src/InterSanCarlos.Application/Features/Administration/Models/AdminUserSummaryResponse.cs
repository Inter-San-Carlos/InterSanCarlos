namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed record AdminUserSummaryResponse(
    Guid UserId,
    Guid PersonId,
    string Email,
    string FullName,
    string? Identification,
    bool IsActive,
    bool IsDeleted,
    bool EmailConfirmed,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? LastLoginAtUtc,
    int ActiveSessionCount,
    IReadOnlyCollection<string> Roles);
