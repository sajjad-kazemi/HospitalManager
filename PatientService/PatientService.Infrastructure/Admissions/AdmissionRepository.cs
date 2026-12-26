using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Infrastructure.Filtering;
using PatientService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using PatientService.Application.Admissions;
using PatientService.Domain.Entities;
using PatientService.Domain.Enums;

namespace PatientService.Infrastructure.Admissions;

public sealed class AdmissionRepository(PatientDbContext dbContext) : IAdmissionRepository
{
    public Task<List<AdmissionProgress>> OpenProgressAsync(Guid[] patientIds, bool showTransfers, bool showDischarges, CancellationToken ct) =>
        dbContext.Admissions.AsNoTracking()
            .Where(a => patientIds.Contains(a.PatientId) &&
                (a.Status == AdmissionStatus.Draft || a.Status == AdmissionStatus.Active))
            .Select(a => new
            {
                a.PatientId, a.Id, a.Status,
                HasRecord = a.MedicalRecords.Any(),
                Transfer = a.Transfers.Where(t => t.Status == TransferStatus.Requested || t.Status == TransferStatus.Approved)
                    .Select(t => (Guid?)t.Id).FirstOrDefault(),
                Discharge = a.Discharges.Where(d => d.Status == DischargeStatus.Requested || d.Status == DischargeStatus.Approved)
                    .Select(d => (Guid?)d.Id).FirstOrDefault()
            })
            .Select(a => new AdmissionProgress(a.PatientId, a.Id, a.Status == AdmissionStatus.Active, a.HasRecord,
                a.Transfer != null || a.Discharge != null,
                showTransfers ? a.Transfer : null, showDischarges ? a.Discharge : null))
            .ToListAsync(ct);

    public Task<bool> HasOpenAdmissionAsync(Guid patientId, CancellationToken cancellationToken) =>
        dbContext.Admissions.AnyAsync(admission =>
            admission.PatientId == patientId &&
            (admission.Status == AdmissionStatus.Draft || admission.Status == AdmissionStatus.Active),
            cancellationToken);

    public Task<Admission?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Admissions.AsNoTracking()
            .SingleOrDefaultAsync(admission => admission.Id == id, cancellationToken);

    public Task<Admission?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Admissions.SingleOrDefaultAsync(admission => admission.Id == id, cancellationToken);

    public Task<bool> HasMedicalRecordAsync(Guid admissionId, CancellationToken cancellationToken) =>
        dbContext.MedicalRecords.AnyAsync(record => record.AdmissionId == admissionId, cancellationToken);
    private static readonly FilterFieldMap<Admission> Fields = new FilterFieldMap<Admission>()
        .Add("patientName", x => x.Patient.FirstName + " " + x.Patient.LastName)
        .DepartmentLabel(x => x.Department)
        .Add("id", a => a.Id).Add("patientId", a => a.PatientId)
        .Add("hasMedicalRecord", a => a.MedicalRecords.Any())
        .Add("status", a => a.Status).Add("admissionDate", a => a.AdmissionDate)
        .Add("createdAt", a => a.CreatedAt).Add("createdByUserId", a => a.CreatedByUserId);

    public Task<PagedResult<Admission>> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        dbContext.Admissions.AsNoTracking().ApplyFilters(request.Filters, request.Match, Fields)
            .ApplySorting(request, Fields, "admissionDate", "admissionDate", "status", "patientName", "departmentName")
            .ThenByDescending(a => a.Id)
            .ToPagedResultAsync(new PageRequest(request.PageNumber, request.PageSize), cancellationToken);

    public async Task<IReadOnlyList<ProcessHistory>> HistoryAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.ProcessHistories.AsNoTracking()
            .Where(h => h.ProcessType == ProcessType.Admission && h.ProcessId == id)
            .OrderBy(h => h.PerformedAt).ThenBy(h => h.Id).ToListAsync(cancellationToken);
    public void Add(Admission admission) => dbContext.Admissions.Add(admission);

    public void AddHistory(ProcessHistory history) => dbContext.ProcessHistories.Add(history);
}
