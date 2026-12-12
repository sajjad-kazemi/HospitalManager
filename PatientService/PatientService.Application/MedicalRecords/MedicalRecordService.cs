using PatientService.Application.Admissions;
using PatientService.Application.Errors;
using PatientService.Domain.Entities;
using PatientService.Domain.Enums;

namespace PatientService.Application.MedicalRecords;

public sealed class MedicalRecordService(
    IMedicalRecordRepository repository, IAdmissionRepository admissions) : IMedicalRecordService
{
    public async Task<MedicalRecordDetails> CreateAsync(Guid admissionId,
        CreateMedicalRecordRequest request, Guid doctorUserId, CancellationToken cancellationToken)
    {
        if (doctorUserId == Guid.Empty)
            throw new ArgumentException("An authenticated employee is required.", nameof(doctorUserId));

        var admission = await admissions.GetByIdAsync(admissionId, cancellationToken)
            ?? throw new NotFoundException("Admission not found.");
        if (admission.Status != AdmissionStatus.Draft)
            throw new ConflictException("Medical records can only be added during Draft admission.");

        var record = new MedicalRecord
        {
            AdmissionId = admissionId,
            Reason = request.Reason.Trim(),
            Notes = request.Notes?.Trim(),
            DoctorUserId = doctorUserId
        };
        var history = new ProcessHistory
        {
            ProcessType = ProcessType.Admission,
            ProcessId = admissionId,
            Step = "CreateMedicalRecord",
            FromStatus = AdmissionStatus.Draft.ToString(),
            ToStatus = AdmissionStatus.Draft.ToString(),
            PerformedByUserId = doctorUserId,
            PerformedAt = record.CreatedAt
        };
        await repository.AddToDraftAsync(record, history, cancellationToken);
        return Map(record);
    }

    public async Task<MedicalRecordDetails?> GetByIdAsync(
        Guid admissionId, Guid recordId, CancellationToken cancellationToken)
    {
        var record = await repository.GetByIdAsync(admissionId, recordId, cancellationToken);
        return record is null ? null : Map(record);
    }

    public async Task<IReadOnlyList<MedicalRecordDetails>> ListAsync(
        Guid admissionId, CancellationToken cancellationToken)
    {
        if (await admissions.GetByIdAsync(admissionId, cancellationToken) is null)
            throw new NotFoundException("Admission not found.");
        var records = await repository.ListAsync(admissionId, cancellationToken);
        return records.Select(Map).ToArray();
    }

    private static MedicalRecordDetails Map(MedicalRecord record) =>
        new(record.Id, record.AdmissionId, record.Reason, record.Notes,
            record.DoctorUserId, record.CreatedAt);
}
