using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Domain.Entities;
namespace PatientService.Application.Transfers;
public interface ITransferRepository
{
    Task<Transfer?> GetAsync(Guid id, bool tracking, CancellationToken cancellationToken);
    Task<bool> HasPendingAsync(Guid admissionId, CancellationToken cancellationToken);
    Task<PagedResult<Transfer>> ListAsync(ListRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProcessHistory>> HistoryAsync(Guid id, CancellationToken cancellationToken);
    void Add(Transfer transfer);
    void AddHistory(ProcessHistory history);
    void ProtectAdmission(Admission admission);
}
