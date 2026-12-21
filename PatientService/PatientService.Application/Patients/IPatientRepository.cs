using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Domain.Entities;

namespace PatientService.Application.Patients;

public interface IPatientRepository
{
    Task<bool> NationalCodeExistsAsync(string nationalCode, CancellationToken cancellationToken);
    Task<Patient?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);
    Task<Patient?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PagedResult<Patient>> ListAsync(ListRequest request, CancellationToken cancellationToken);
    void Add(Patient patient);
}
