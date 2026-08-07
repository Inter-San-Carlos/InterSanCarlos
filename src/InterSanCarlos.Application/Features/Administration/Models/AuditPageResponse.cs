namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed record AuditPageResponse(
    IReadOnlyCollection<AuditEntryResponse> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);
