namespace PatientService.Application.Pagination;

/// <summary>A page of matching items and the total number of matches.</summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
