namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed class AdminUserSearchRequest
{
    public string? Search { get; init; }

    public string Status { get; init; } = "all";

    public string? Role { get; init; }

    public string Sort { get; init; } = "name";

    public string Direction { get; init; } = "asc";

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 25;
}
