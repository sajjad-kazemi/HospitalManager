using PatientService.Domain.Enums;
namespace PatientService.Application.Transfers;
public sealed record TransferDetails(Guid Id, Guid AdmissionId, Guid FromDepartmentId,
    Guid ToDepartmentId, string Reason, TransferStatus Status, Guid RequestedByUserId,
    Guid? ApprovedByUserId, DateTimeOffset RequestedAt, DateTimeOffset? ApprovedAt,
    DateTimeOffset? CompletedAt);
public sealed record TransferHistoryDetails(Guid Id, string Step, string? FromStatus,
    string ToStatus, Guid PerformedByUserId, DateTimeOffset PerformedAt);
