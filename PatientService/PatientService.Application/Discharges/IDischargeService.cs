using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
namespace PatientService.Application.Discharges;
public interface IDischargeService
{
    Task<DischargeDetails> RequestAsync(CreateDischargeRequest request, Guid actor, CancellationToken cancellationToken);
    Task<DischargeDetails> ApproveAsync(Guid id, Guid actor, CancellationToken cancellationToken);
    Task<DischargeDetails> RejectAsync(Guid id, Guid actor, CancellationToken cancellationToken);
    Task<DischargeDetails> CompleteAsync(Guid id, Guid actor, CancellationToken cancellationToken);
    Task<DischargeDetails?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<PagedResult<DischargeDetails>> ListAsync(ListRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<DischargeHistoryDetails>> HistoryAsync(Guid id, CancellationToken cancellationToken);
}
