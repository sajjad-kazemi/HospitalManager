using Microsoft.EntityFrameworkCore;
using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Application.Transfers;
using PatientService.Domain.Entities;
using PatientService.Domain.Enums;
using PatientService.Infrastructure.Filtering;
using PatientService.Infrastructure.Persistence;
namespace PatientService.Infrastructure.Transfers;

public sealed class TransferRepository(PatientDbContext db) : ITransferRepository
{
    private static readonly FilterFieldMap<Transfer> Fields = new FilterFieldMap<Transfer>()
        .Add("patientName", x => x.Admission.Patient.FirstName + " " + x.Admission.Patient.LastName)
        .DepartmentLabel(x => x.FromDepartment, x => x.ToDepartment)
        .Add("id", t => t.Id).Add("admissionId", t => t.AdmissionId)
        .Add("fromDepartmentId", t => t.FromDepartmentId).Add("toDepartmentId", t => t.ToDepartmentId)
        .Add("status", t => t.Status).Add("reason", t => t.Reason).Add("requestedAt", t => t.RequestedAt);
    public Task<Transfer?> GetAsync(Guid id, bool tracking, CancellationToken cancellationToken) =>
        (tracking ? db.Transfers : db.Transfers.AsNoTracking())
            .SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
    public Task<bool> HasPendingAsync(Guid admissionId, CancellationToken cancellationToken) =>
        db.Transfers.AnyAsync(t => t.AdmissionId == admissionId &&
            (t.Status == TransferStatus.Requested || t.Status == TransferStatus.Approved), cancellationToken);
    public Task<PagedResult<Transfer>> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        db.Transfers.AsNoTracking().ApplyFilters(request.Filters, request.Match, Fields)
            .ApplySorting(request, Fields, "requestedAt", "requestedAt", "status", "reason", "patientName", "departmentName")
            .ThenByDescending(t => t.Id)
            .ToPagedResultAsync(new PageRequest(request.PageNumber, request.PageSize), cancellationToken);
    public async Task<IReadOnlyList<ProcessHistory>> HistoryAsync(Guid id, CancellationToken cancellationToken) =>
        await db.ProcessHistories.AsNoTracking()
            .Where(h => h.ProcessType == ProcessType.Transfer && h.ProcessId == id)
            .OrderBy(h => h.PerformedAt).ThenBy(h => h.Id).ToListAsync(cancellationToken);
    public void Add(Transfer transfer) => db.Transfers.Add(transfer);
    public void AddHistory(ProcessHistory history) => db.ProcessHistories.Add(history);
    // Force a version-checked admission UPDATE even for request/approval.
    // Concurrent transfer/discharge/department changes invalidate this operation.
    public void ProtectAdmission(Admission admission) =>
        db.Entry(admission).Property(a => a.Status).IsModified = true;
}
