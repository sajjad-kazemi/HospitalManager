namespace PatientService.Application.MedicalRecords;

public sealed record CreateMedicalRecordRequest(string Reason, string? Notes);
