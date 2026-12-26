using Microsoft.EntityFrameworkCore;
using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Application.Discharges;
using PatientService.Domain.Entities;
using PatientService.Domain.Enums;
using PatientService.Infrastructure.Filtering;
using PatientService.Infrastructure.Persistence;
namespace PatientService.Infrastructure.Discharges;

public sealed class DischargeRepository(PatientDbContext db) : IDischargeRepository
{
    private static readonly FilterFieldMap<Discharge> Fields = new FilterFieldMap<Discharge>()
        .Add("patientName", x => x.Admission.Patient.FirstName + " " + x.Admission.Patient.LastName)
        .DepartmentLabel(x => x.Admission.Department)
        .Add("id", t => t.Id).Add("admissionId", t => t.AdmissionId)

        .Add("status", t => t.Status).Add("reason", t => t.Reason).Add("requestedAt", t => t.RequestedAt);
    public Task<Discharge?> GetAsync(Guid id, bool tracking, CancellationToken cancellationToken) =>
        (tracking ? db.Discharges : db.Discharges.AsNoTracking())
            .SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
    public Task<bool> HasPendingAsync(Guid admissionId, CancellationToken cancellationToken) =>
        db.Discharges.AnyAsync(t => t.AdmissionId == admissionId &&
            (t.Status == DischargeStatus.Requested || t.Status == DischargeStatus.Approved), cancellationToken);
    public Task<PagedResult<Discharge>> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        db.Discharges.AsNoTracking().ApplyFilters(request.Filters, request.Match, Fields)
            .ApplySorting(request, Fields, "requestedAt", "requestedAt", "status", "reason", "patientName", "departmentName")
            .ThenByDescending(t => t.Id)
            .ToPagedResultAsync(new PageRequest(request.PageNumber, request.PageSize), cancellationToken);
    public async Task<IReadOnlyList<ProcessHistory>> HistoryAsync(Guid id, CancellationToken cancellationToken) =>
        await db.ProcessHistories.AsNoTracking()
            .Where(h => h.ProcessType == ProcessType.Discharge && h.ProcessId == id)
            .OrderBy(h => h.PerformedAt).ThenBy(h => h.Id).ToListAsync(cancellationToken);
    public void Add(Discharge discharge) => db.Discharges.Add(discharge);
    public void AddHistory(ProcessHistory history) => db.ProcessHistories.Add(history);
    // Force a version-checked admission UPDATE even for request/approval.
    // Concurrent discharge/discharge/department changes invalidate this operation.
    public void ProtectAdmission(Admission admission) =>
        db.Entry(admission).Property(a => a.Status).IsModified = true;
}
