using Microsoft.EntityFrameworkCore;
using PatientService.Application.Clinical;
using PatientService.Application.Errors;
using PatientService.Application.Pagination;
using PatientService.Domain.Enums;
using PatientService.Infrastructure.Persistence;

namespace PatientService.Infrastructure.Clinical;

public sealed class ClinicalQueries(PatientDbContext db) : IClinicalQueries
{
    public async Task<DashboardCounts> CountsAsync(ClinicalAccess access, CancellationToken ct)
    {
        var drafts = db.Admissions.Where(a => a.Status == AdmissionStatus.Draft);
        return new DashboardCounts(
            access.Admissions ? await drafts.CountAsync(a => !a.MedicalRecords.Any(), ct) : null,
            access.Admissions ? await drafts.CountAsync(a => a.MedicalRecords.Any(), ct) : null,
            access.Admissions ? await db.Admissions.CountAsync(a => a.Status == AdmissionStatus.Active, ct) : null,
            access.Transfers ? await db.Transfers.CountAsync(t => t.Status == TransferStatus.Requested, ct) : null,
            access.Transfers ? await db.Transfers.CountAsync(t => t.Status == TransferStatus.Approved, ct) : null,
            access.Discharges ? await db.Discharges.CountAsync(d => d.Status == DischargeStatus.Requested, ct) : null,
            access.Discharges ? await db.Discharges.CountAsync(d => d.Status == DischargeStatus.Approved, ct) : null);
    }

    public Task<List<PatientSummary>> PatientsAsync(Guid[] admissionIds, CancellationToken ct) =>
        db.Admissions.AsNoTracking().Where(a => admissionIds.Contains(a.Id))
            .Select(a => new PatientSummary(a.Id, a.PatientId, a.Patient.FirstName, a.Patient.LastName,
                a.Patient.NationalCode, a.DepartmentId, a.RoomNumber, a.BedNumber)).ToListAsync(ct);

    public async Task<PagedResult<TimelineEvent>> TimelineAsync(Guid patientId, ClinicalAccess access,
        PageRequest page, CancellationToken ct)
    {
        var patient = db.Patients.Where(p => p.Id == patientId);
        if (!await patient.AnyAsync(ct)) throw new NotFoundException("Patient not found.");
        var events = patient.Select(p => new
        {
            p.Id, At = p.CreatedAt, Step = "RegisterPatient", Resource = "patients",
            ResourceId = p.Id, AdmissionId = (Guid?)null, Detail = (string?)null
        });
        var admissions = db.Admissions.Where(a => a.PatientId == patientId);
        var history = db.ProcessHistories;
        // Medical records have their own IDs. A completed discharge also writes an admission event.
        if (access.Admissions)
            events = events.Concat(from h in history
                join a in admissions on h.ProcessId equals a.Id
                where h.ProcessType == ProcessType.Admission && h.Step != "CreateMedicalRecord"
                    && (!access.Discharges || h.Step != "CompleteDischarge")
                select new { h.Id, At = h.PerformedAt, h.Step, Resource = "admissions",
                    ResourceId = a.Id, AdmissionId = (Guid?)a.Id, Detail = (string?)null });
        if (access.Records)
            events = events.Concat(db.MedicalRecords.Where(r => r.Admission.PatientId == patientId)
                .Select(r => new { r.Id, At = r.CreatedAt, Step = "CreateMedicalRecord", Resource = "records",
                    ResourceId = r.Id, AdmissionId = (Guid?)r.AdmissionId, Detail = (string?)r.Reason }));
        if (access.Transfers)
            events = events.Concat(from h in history
                join t in db.Transfers on h.ProcessId equals t.Id
                where h.ProcessType == ProcessType.Transfer && t.Admission.PatientId == patientId
                select new { h.Id, At = h.PerformedAt, h.Step, Resource = "transfers",
                    ResourceId = t.Id, AdmissionId = (Guid?)t.AdmissionId, Detail = (string?)t.Reason });
        if (access.Discharges)
            events = events.Concat(from h in history
                join d in db.Discharges on h.ProcessId equals d.Id
                where h.ProcessType == ProcessType.Discharge && d.Admission.PatientId == patientId
                select new { h.Id, At = h.PerformedAt, h.Step, Resource = "discharges",
                    ResourceId = d.Id, AdmissionId = (Guid?)d.AdmissionId, Detail = (string?)d.Reason });

        var result = await events.OrderByDescending(e => e.At).ThenByDescending(e => e.Id)
            .ToPagedResultAsync(page, ct);
        return new(result.Items.Select(e => new TimelineEvent(e.Id, e.At, e.Step, e.Resource,
            e.ResourceId, e.AdmissionId, e.Detail)).ToArray(), page.PageNumber, page.PageSize, result.TotalCount);
    }
}
