namespace PatientService.Application.Transfers;
public sealed record CreateTransferRequest(Guid AdmissionId, Guid ToDepartmentId, string Reason);
