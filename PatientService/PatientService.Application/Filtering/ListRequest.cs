namespace PatientService.Application.Filtering;

/// <summary>Reusable paged search with flat AND/OR filters.</summary>
public sealed record ListRequest
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string Match { get; init; } = "and";
    public IReadOnlyList<FilterRequest> Filters { get; init; } = [];
}
