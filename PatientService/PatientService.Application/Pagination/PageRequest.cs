namespace PatientService.Application.Pagination;

/// <summary>One-based paging options shared by list use cases.</summary>
public sealed record PageRequest(int PageNumber = 1, int PageSize = 20);
