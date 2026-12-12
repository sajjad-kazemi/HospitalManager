namespace PatientService.Application.Departments;

public interface IDepartmentDirectory
{
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<DepartmentDetails>> ListAsync(CancellationToken cancellationToken);
}
