using Microsoft.EntityFrameworkCore;
using PatientService.Application.Departments;

namespace PatientService.Infrastructure.Departments;

public sealed class DepartmentDirectory(PatientDbContext db) : IDepartmentDirectory
{
    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Departments.AnyAsync(department => department.Id == id, cancellationToken);

    public async Task<IReadOnlyList<DepartmentDetails>> ListAsync(CancellationToken cancellationToken) =>
        await db.Departments.AsNoTracking().OrderBy(department => department.Name)
            .Select(department => new DepartmentDetails(department.Id, department.Name, department.Code))
            .ToListAsync(cancellationToken);
}
