namespace PatientService.Application.Employees;

public sealed record ListEmployeesQuery
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? Search { get; init; }
    public string? Role { get; init; }
    public string Status { get; init; } = "active";
}

public sealed record UpdateEmployeeRequest(
    string FirstName, string LastName, string Email, IReadOnlyList<string> Roles, string Version);

public sealed record RestoreEmployeeRequest(string Version);
