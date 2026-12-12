namespace PatientService.Application.Admissions;
public sealed record AdmissionHistoryDetails(Guid Id, string Step, string? FromStatus,
    string ToStatus, Guid PerformedByUserId, DateTimeOffset PerformedAt);
