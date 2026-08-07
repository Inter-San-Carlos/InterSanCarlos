namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed record AdminUserDetailResponse(
    Guid UserId,
    Guid PersonId,
    string Email,
    string FullName,
    string FirstName,
    string LastName1,
    string? LastName2,
    string? Identification,
    DateOnly? BirthDate,
    string? Phone,
    string? Nationality,
    string? Address,
    bool IsActive,
    bool IsDeleted,
    bool EmailConfirmed,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    DateTimeOffset? LastLoginAtUtc,
    int ActiveSessionCount,
    IReadOnlyCollection<string> Roles);
