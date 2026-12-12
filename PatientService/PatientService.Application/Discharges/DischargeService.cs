using PatientService.Application.Admissions;
using PatientService.Application.Errors;
using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Application.Persistence;
using PatientService.Application.Transfers;
using PatientService.Domain.Entities;
using PatientService.Domain.Enums;
namespace PatientService.Application.Discharges;

public sealed class DischargeService(IDischargeRepository discharges, IAdmissionRepository admissions,
    ITransferRepository transfers, IUnitOfWork unitOfWork) : IDischargeService
{
    public async Task<DischargeDetails> RequestAsync(CreateDischargeRequest request, Guid actor, CancellationToken cancellationToken)
    {
        var admission = await ActiveAdmissionAsync(request.AdmissionId, cancellationToken);
        if (await discharges.HasPendingAsync(admission.Id, cancellationToken))
            throw new ConflictException("An open discharge already exists for this admission.");
        if (await transfers.HasPendingAsync(admission.Id, cancellationToken))
            throw new ConflictException("Complete or reject the open transfer before requesting discharge.");
        var discharge = new Discharge
        {
            AdmissionId = admission.Id, Reason = request.Reason.Trim(), RequestedByUserId = actor
        };
        discharges.Add(discharge);
        discharges.ProtectAdmission(admission);
        AddHistory(discharge, null, "RequestDischarge", actor);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(discharge);
    }

    public Task<DischargeDetails> ApproveAsync(Guid id, Guid actor, CancellationToken cancellationToken) =>
        TransitionAsync(id, DischargeStatus.Approved, actor, cancellationToken);
    public Task<DischargeDetails> RejectAsync(Guid id, Guid actor, CancellationToken cancellationToken) =>
        TransitionAsync(id, DischargeStatus.Rejected, actor, cancellationToken);
    public Task<DischargeDetails> CompleteAsync(Guid id, Guid actor, CancellationToken cancellationToken) =>
        TransitionAsync(id, DischargeStatus.Completed, actor, cancellationToken);

    private async Task<DischargeDetails> TransitionAsync(Guid id, DischargeStatus target,
        Guid actor, CancellationToken cancellationToken)
    {
        var discharge = await discharges.GetAsync(id, true, cancellationToken)
            ?? throw new NotFoundException("Discharge not found.");
        var required = target == DischargeStatus.Completed ? DischargeStatus.Approved : DischargeStatus.Requested;
        if (discharge.Status != required)
            throw new ConflictException("The discharge cannot perform this transition.");
        var admission = await ActiveAdmissionAsync(discharge.AdmissionId, cancellationToken);
        var from = discharge.Status;
        discharge.Status = target;
        if (target == DischargeStatus.Approved)
        {
            discharge.ApprovedByUserId = actor;
            discharge.ApprovedAt = DateTimeOffset.UtcNow;
        }
        if (target == DischargeStatus.Completed)
        {
            if (await transfers.HasPendingAsync(admission.Id, cancellationToken))
                throw new ConflictException("An open transfer must be resolved before discharge.");
            var completedAt = DateTimeOffset.UtcNow;
            discharge.CompletedAt = completedAt;
            admission.Status = AdmissionStatus.Discharged;
            admission.DischargeDate = completedAt;
            discharges.AddHistory(new ProcessHistory
            {
                ProcessType = ProcessType.Admission, ProcessId = admission.Id,
                Step = "CompleteDischarge", FromStatus = AdmissionStatus.Active.ToString(),
                ToStatus = AdmissionStatus.Discharged.ToString(),
                PerformedByUserId = actor, PerformedAt = completedAt
            });
        }
        discharges.ProtectAdmission(admission);
        AddHistory(discharge, from, target switch
        {
            DischargeStatus.Approved => "ApproveDischarge",
            DischargeStatus.Rejected => "RejectDischarge",
            _ => "CompleteDischarge"
        }, actor);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(discharge);
    }

    private async Task<Admission> ActiveAdmissionAsync(Guid id, CancellationToken cancellationToken)
    {
        var admission = await admissions.GetForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException("Admission not found.");
        if (admission.Status != AdmissionStatus.Active || admission.DepartmentId is null)
            throw new ConflictException("Discharge requires an Active admission with a department.");
        return admission;
    }
    private void AddHistory(Discharge discharge, DischargeStatus? from, string step, Guid actor) =>
        discharges.AddHistory(new ProcessHistory
        {
            ProcessType = ProcessType.Discharge, ProcessId = discharge.Id, Step = step,
            FromStatus = from?.ToString(), ToStatus = discharge.Status.ToString(), PerformedByUserId = actor
        });

    public async Task<DischargeDetails?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var discharge = await discharges.GetAsync(id, false, cancellationToken);
        return discharge is null ? null : Map(discharge);
    }
    public async Task<PagedResult<DischargeDetails>> ListAsync(ListRequest request, CancellationToken cancellationToken)
    {
        var page = await discharges.ListAsync(request, cancellationToken);
        return new(page.Items.Select(Map).ToArray(), page.PageNumber, page.PageSize, page.TotalCount);
    }
    public async Task<IReadOnlyList<DischargeHistoryDetails>> HistoryAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await discharges.GetAsync(id, false, cancellationToken) is null)
            throw new NotFoundException("Discharge not found.");
        var history = await discharges.HistoryAsync(id, cancellationToken);
        return history.Select(h => new DischargeHistoryDetails(h.Id, h.Step, h.FromStatus,
            h.ToStatus, h.PerformedByUserId, h.PerformedAt)).ToArray();
    }
    private static DischargeDetails Map(Discharge d) => new(d.Id, d.AdmissionId, d.Reason,
        d.Status, d.RequestedByUserId, d.ApprovedByUserId, d.RequestedAt, d.ApprovedAt, d.CompletedAt);
}
