using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
namespace PatientService.Application.Admissions;

public interface IAdmissionService
{
    Task<List<AdmissionProgress>> OpenProgressAsync(Guid[] patientIds, bool showTransfers, bool showDischarges, CancellationToken ct);
    Task<AdmissionDetails> CreateAsync(
        CreateAdmissionRequest request, Guid performedByUserId, CancellationToken cancellationToken);
    Task<AdmissionDetails> AssignDepartmentAsync(Guid id, AssignDepartmentRequest request,
        Guid performedByUserId, CancellationToken cancellationToken);
    Task<PagedResult<AdmissionDetails>> ListAsync(ListRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<AdmissionHistoryDetails>> HistoryAsync(Guid id, CancellationToken cancellationToken);
    Task<AdmissionDetails?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
