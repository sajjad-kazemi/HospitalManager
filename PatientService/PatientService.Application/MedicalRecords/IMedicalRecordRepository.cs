using PatientService.Domain.Entities;

namespace PatientService.Application.MedicalRecords;

public interface IMedicalRecordRepository
{
    Task AddToDraftAsync(MedicalRecord record, ProcessHistory history, CancellationToken cancellationToken);
    Task<MedicalRecord?> GetByIdAsync(Guid admissionId, Guid recordId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MedicalRecord>> ListAsync(Guid admissionId, CancellationToken cancellationToken);
}
