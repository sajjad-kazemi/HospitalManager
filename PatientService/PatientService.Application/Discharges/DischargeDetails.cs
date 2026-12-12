using PatientService.Domain.Enums;
namespace PatientService.Application.Discharges;
public sealed record DischargeDetails(Guid Id, Guid AdmissionId, string Reason,
    DischargeStatus Status, Guid RequestedByUserId, Guid? ApprovedByUserId,
    DateTimeOffset RequestedAt, DateTimeOffset? ApprovedAt, DateTimeOffset? CompletedAt);
public sealed record DischargeHistoryDetails(Guid Id, string Step, string? FromStatus,
    string ToStatus, Guid PerformedByUserId, DateTimeOffset PerformedAt);
