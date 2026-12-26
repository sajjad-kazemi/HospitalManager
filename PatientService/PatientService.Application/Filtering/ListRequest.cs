namespace PatientService.Application.Filtering;

/// <summary>Reusable paged search with flat AND/OR filters.</summary>
public sealed record SortRequest(string Col, string Direction);

public sealed record ListRequest
{
    public IReadOnlyList<SortRequest> Sort { get; init; } = [];
    public IReadOnlyList<FilterRequest> ColumnFilters { get; init; } = [];
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string Match { get; init; } = "and";
    public IReadOnlyList<FilterRequest> Filters { get; init; } = [];
}
