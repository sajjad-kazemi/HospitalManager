using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Domain.Entities;
namespace PatientService.Application.Discharges;
public interface IDischargeRepository
{
    Task<Discharge?> GetAsync(Guid id, bool tracking, CancellationToken cancellationToken);
    Task<bool> HasPendingAsync(Guid admissionId, CancellationToken cancellationToken);
    Task<PagedResult<Discharge>> ListAsync(ListRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProcessHistory>> HistoryAsync(Guid id, CancellationToken cancellationToken);
    void Add(Discharge discharge);
    void AddHistory(ProcessHistory history);
    void ProtectAdmission(Admission admission);
}
