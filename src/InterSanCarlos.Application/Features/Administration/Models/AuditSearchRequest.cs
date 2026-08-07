namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed class AuditSearchRequest
{
    public string? Search { get; init; }

    public string? Action { get; init; }

    public string? RecordId { get; init; }

    public string Source { get; init; } = "all";

    public DateOnly? DateFrom { get; init; }

    public DateOnly? DateTo { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 25;
}
