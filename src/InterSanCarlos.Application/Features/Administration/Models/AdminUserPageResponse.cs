namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed record AdminUserPageResponse(
    IReadOnlyCollection<AdminUserSummaryResponse> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);
