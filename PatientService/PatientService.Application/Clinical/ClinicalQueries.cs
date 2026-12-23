using PatientService.Application.Pagination;

namespace PatientService.Application.Clinical;

public sealed record ClinicalAccess(bool Admissions, bool Records, bool Transfers, bool Discharges);
public sealed record DashboardCounts(int? AwaitingRecord, int? AwaitingDepartment, int? Active,
    int? TransfersRequested, int? TransfersApproved, int? DischargesRequested, int? DischargesApproved);
public sealed record PatientSummary(Guid AdmissionId, Guid PatientId, string FirstName, string LastName,
    string NationalCode, Guid? DepartmentId, string? RoomNumber, string? BedNumber);
public sealed record TimelineEvent(Guid Id, DateTimeOffset At, string Step, string Resource,
    Guid ResourceId, Guid? AdmissionId, string? Detail);

public interface IClinicalQueries
{
    Task<DashboardCounts> CountsAsync(ClinicalAccess access, CancellationToken ct);
    Task<List<PatientSummary>> PatientsAsync(Guid[] admissionIds, CancellationToken ct);
    Task<PagedResult<TimelineEvent>> TimelineAsync(Guid patientId, ClinicalAccess access, PageRequest page, CancellationToken ct);
}
