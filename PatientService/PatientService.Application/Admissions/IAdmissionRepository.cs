using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Domain.Entities;

namespace PatientService.Application.Admissions;

public interface IAdmissionRepository
{
    Task<bool> HasOpenAdmissionAsync(Guid patientId, CancellationToken cancellationToken);
    Task<Admission?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Admission?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> HasMedicalRecordAsync(Guid admissionId, CancellationToken cancellationToken);
    Task<PagedResult<Admission>> ListAsync(ListRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProcessHistory>> HistoryAsync(Guid id, CancellationToken cancellationToken);
    void Add(Admission admission);
    void AddHistory(ProcessHistory history);
}
