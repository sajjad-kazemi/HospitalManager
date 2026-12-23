namespace PatientService.Application.Admissions;

public sealed record AdmissionProgress(Guid PatientId, Guid AdmissionId, bool IsActive, bool HasMedicalRecord,
    bool HasPendingRequest, Guid? TransferId, Guid? DischargeId);
