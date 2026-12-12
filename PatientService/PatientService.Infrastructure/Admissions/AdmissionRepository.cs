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
        .Add("id", a => a.Id).Add("patientId", a => a.PatientId)
        .Add("status", a => a.Status).Add("admissionDate", a => a.AdmissionDate)
        .Add("createdAt", a => a.CreatedAt).Add("createdByUserId", a => a.CreatedByUserId);

    public Task<PagedResult<Admission>> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        dbContext.Admissions.AsNoTracking().ApplyFilters(request.Filters, request.Match, Fields)
            .OrderByDescending(a => a.AdmissionDate).ThenByDescending(a => a.Id)
            .ToPagedResultAsync(new PageRequest(request.PageNumber, request.PageSize), cancellationToken);

    public async Task<IReadOnlyList<ProcessHistory>> HistoryAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.ProcessHistories.AsNoTracking()
            .Where(h => h.ProcessType == ProcessType.Admission && h.ProcessId == id)
            .OrderBy(h => h.PerformedAt).ThenBy(h => h.Id).ToListAsync(cancellationToken);
    public void Add(Admission admission) => dbContext.Admissions.Add(admission);

    public void AddHistory(ProcessHistory history) => dbContext.ProcessHistories.Add(history);
}
