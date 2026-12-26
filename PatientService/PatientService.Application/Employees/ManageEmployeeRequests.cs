namespace PatientService.Application.Employees;

public sealed record ListEmployeesQuery
{
    public string? Sort { get; init; }
    public string? NameContains { get; init; }
    public string? EmailContains { get; init; }
    public DateTimeOffset? CreatedFrom { get; init; }
    public DateTimeOffset? CreatedUntil { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? Search { get; init; }
    public string? Role { get; init; }
    public string Status { get; init; } = "active";
}

public sealed record UpdateEmployeeRequest(
    string FirstName, string LastName, string Email, IReadOnlyList<string> Roles, string Version);

public sealed record RestoreEmployeeRequest(string Version);
