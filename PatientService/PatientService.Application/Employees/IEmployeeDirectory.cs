using PatientService.Application.Pagination;

namespace PatientService.Application.Employees;

public interface IEmployeeDirectory
{
    Task<PagedResult<EmployeeDetails>> ListAsync(ListEmployeesQuery query,
        string authorizationHeader, CancellationToken cancellationToken);
    Task<EmployeeDetails> UpdateAsync(Guid id, UpdateEmployeeRequest request,
        string authorizationHeader, CancellationToken cancellationToken);
    Task<EmployeeDetails> SetActiveAsync(Guid id, string version, bool active,
        string authorizationHeader, CancellationToken cancellationToken);

    Task<EmployeeDetails?> GetByIdAsync(
        Guid id,
        string authorizationHeader,
        CancellationToken cancellationToken);

    Task<EmployeeDetails> CreateAsync(
    CreateEmployeeRequest request,
    string authorizationHeader,
    CancellationToken cancellationToken);

    Task<EmployeeDetails> AssignRoleAsync(
    Guid employeeId,
    AssignEmployeeRoleRequest request,
    string authorizationHeader,
    CancellationToken cancellationToken);
}
