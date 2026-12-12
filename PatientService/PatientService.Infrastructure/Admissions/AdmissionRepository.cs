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
    public void Add(Admission admission) => dbContext.Admissions.Add(admission);

    public void AddHistory(ProcessHistory history) => dbContext.ProcessHistories.Add(history);
}
