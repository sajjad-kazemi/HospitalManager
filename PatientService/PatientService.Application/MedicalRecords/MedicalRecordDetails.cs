namespace PatientService.Application.MedicalRecords;

public sealed record MedicalRecordDetails(
    Guid Id, Guid AdmissionId, string Reason, string? Notes,
    Guid DoctorUserId, DateTimeOffset CreatedAt);
