namespace PatientService.Application.Discharges;
public sealed record CreateDischargeRequest(Guid AdmissionId, string Reason);
