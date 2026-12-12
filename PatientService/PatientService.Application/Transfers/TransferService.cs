using PatientService.Application.Discharges;
using PatientService.Application.Admissions;
using PatientService.Application.Departments;
using PatientService.Application.Errors;
using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Application.Persistence;
using PatientService.Domain.Entities;
using PatientService.Domain.Enums;
namespace PatientService.Application.Transfers;

public sealed class TransferService(ITransferRepository transfers, IAdmissionRepository admissions,
    IDepartmentDirectory departments, IUnitOfWork unitOfWork, IDischargeRepository discharges) : ITransferService
{
    public async Task<TransferDetails> RequestAsync(CreateTransferRequest request, Guid actor, CancellationToken cancellationToken)
    {
        var admission = await ActiveAdmissionAsync(request.AdmissionId, cancellationToken);
        if (admission.DepartmentId == request.ToDepartmentId)
            throw new ConflictException("The patient is already in this department.");
        if (!await departments.ExistsAsync(request.ToDepartmentId, cancellationToken))
            throw new NotFoundException("Department not found.");
        if (await transfers.HasPendingAsync(admission.Id, cancellationToken))
            throw new ConflictException("An open transfer already exists for this admission.");
        if (await discharges.HasPendingAsync(admission.Id, cancellationToken))
            throw new ConflictException("Resolve the open discharge before requesting a transfer.");
        var transfer = new Transfer
        {
            AdmissionId = admission.Id, FromDepartmentId = admission.DepartmentId!.Value,
            ToDepartmentId = request.ToDepartmentId, Reason = request.Reason.Trim(), RequestedByUserId = actor
        };
        transfers.Add(transfer);
        transfers.ProtectAdmission(admission);
        AddHistory(transfer, null, "RequestTransfer", actor);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(transfer);
    }

    public Task<TransferDetails> ApproveAsync(Guid id, Guid actor, CancellationToken cancellationToken) =>
        TransitionAsync(id, TransferStatus.Approved, actor, cancellationToken);
    public Task<TransferDetails> RejectAsync(Guid id, Guid actor, CancellationToken cancellationToken) =>
        TransitionAsync(id, TransferStatus.Rejected, actor, cancellationToken);
    public Task<TransferDetails> CompleteAsync(Guid id, Guid actor, CancellationToken cancellationToken) =>
        TransitionAsync(id, TransferStatus.Completed, actor, cancellationToken);

    private async Task<TransferDetails> TransitionAsync(Guid id, TransferStatus target, Guid actor, CancellationToken cancellationToken)
    {
        var transfer = await transfers.GetAsync(id, true, cancellationToken)
            ?? throw new NotFoundException("Transfer not found.");
        var required = target == TransferStatus.Completed ? TransferStatus.Approved : TransferStatus.Requested;
        if (transfer.Status != required)
            throw new ConflictException("The transfer cannot perform this transition.");
        var admission = await ActiveAdmissionAsync(transfer.AdmissionId, cancellationToken);
        if (admission.DepartmentId != transfer.FromDepartmentId)
            throw new ConflictException("The admission department has changed.");
        var from = transfer.Status;
        transfer.Status = target;
        if (target == TransferStatus.Approved)
        {
            transfer.ApprovedByUserId = actor;
            transfer.ApprovedAt = DateTimeOffset.UtcNow;
        }
        if (target == TransferStatus.Completed)
        {
            admission.DepartmentId = transfer.ToDepartmentId;
            transfer.CompletedAt = DateTimeOffset.UtcNow;
        }
        transfers.ProtectAdmission(admission);
        AddHistory(transfer, from, target switch
        {
            TransferStatus.Approved => "ApproveTransfer",
            TransferStatus.Rejected => "RejectTransfer",
            _ => "CompleteTransfer"
        }, actor);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(transfer);
    }

    private async Task<Admission> ActiveAdmissionAsync(Guid id, CancellationToken cancellationToken)
    {
        var admission = await admissions.GetForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException("Admission not found.");
        if (admission.Status != AdmissionStatus.Active || admission.DepartmentId is null)
            throw new ConflictException("Transfers require an Active admission with a department.");
        return admission;
    }

    private void AddHistory(Transfer transfer, TransferStatus? from, string step, Guid actor) =>
        transfers.AddHistory(new ProcessHistory
        {
            ProcessType = ProcessType.Transfer, ProcessId = transfer.Id, Step = step,
            FromStatus = from?.ToString(), ToStatus = transfer.Status.ToString(), PerformedByUserId = actor
        });

    public async Task<TransferDetails?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var transfer = await transfers.GetAsync(id, false, cancellationToken);
        return transfer is null ? null : Map(transfer);
    }
    public async Task<PagedResult<TransferDetails>> ListAsync(ListRequest request, CancellationToken cancellationToken)
    {
        var page = await transfers.ListAsync(request, cancellationToken);
        return new(page.Items.Select(Map).ToArray(), page.PageNumber, page.PageSize, page.TotalCount);
    }
    public async Task<IReadOnlyList<TransferHistoryDetails>> HistoryAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await transfers.GetAsync(id, false, cancellationToken) is null)
            throw new NotFoundException("Transfer not found.");
        var history = await transfers.HistoryAsync(id, cancellationToken);
        return history.Select(h => new TransferHistoryDetails(h.Id, h.Step, h.FromStatus,
            h.ToStatus, h.PerformedByUserId, h.PerformedAt)).ToArray();
    }
    private static TransferDetails Map(Transfer t) => new(t.Id, t.AdmissionId, t.FromDepartmentId,
        t.ToDepartmentId, t.Reason, t.Status, t.RequestedByUserId, t.ApprovedByUserId,
        t.RequestedAt, t.ApprovedAt, t.CompletedAt);
}
