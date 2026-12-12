using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
namespace PatientService.Application.Transfers;
public interface ITransferService
{
    Task<TransferDetails> RequestAsync(CreateTransferRequest request, Guid actor, CancellationToken cancellationToken);
    Task<TransferDetails> ApproveAsync(Guid id, Guid actor, CancellationToken cancellationToken);
    Task<TransferDetails> RejectAsync(Guid id, Guid actor, CancellationToken cancellationToken);
    Task<TransferDetails> CompleteAsync(Guid id, Guid actor, CancellationToken cancellationToken);
    Task<TransferDetails?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<PagedResult<TransferDetails>> ListAsync(ListRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<TransferHistoryDetails>> HistoryAsync(Guid id, CancellationToken cancellationToken);
}
