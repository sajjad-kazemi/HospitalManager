namespace PatientService.Application.MedicalRecords;

public interface IMedicalRecordService
{
    Task<MedicalRecordDetails> CreateAsync(Guid admissionId, CreateMedicalRecordRequest request,
        Guid doctorUserId, CancellationToken cancellationToken);
    Task<MedicalRecordDetails?> GetByIdAsync(Guid admissionId, Guid recordId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MedicalRecordDetails>> ListAsync(Guid admissionId, CancellationToken cancellationToken);
}
