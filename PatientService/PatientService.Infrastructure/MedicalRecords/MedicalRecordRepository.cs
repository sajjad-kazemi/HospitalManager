using System.Data;
using Microsoft.EntityFrameworkCore;
using PatientService.Application.Errors;
using PatientService.Application.MedicalRecords;
using PatientService.Domain.Entities;
using PatientService.Domain.Enums;

namespace PatientService.Infrastructure.MedicalRecords;

public sealed class MedicalRecordRepository(PatientDbContext db) : IMedicalRecordRepository
{
    public async Task AddToDraftAsync(
        MedicalRecord record, ProcessHistory history, CancellationToken cancellationToken)
    {
        // Hold the admission read lock until commit: a concurrent status update must wait.
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var status = await db.Admissions.Where(admission => admission.Id == record.AdmissionId)
            .Select(admission => (AdmissionStatus?)admission.Status)
            .SingleOrDefaultAsync(cancellationToken);
        if (status is null)
            throw new NotFoundException("Admission not found.");
        if (status != AdmissionStatus.Draft)
            throw new ConflictException("The admission is no longer Draft.");

        db.MedicalRecords.Add(record);
        db.ProcessHistories.Add(history);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task<MedicalRecord?> GetByIdAsync(
        Guid admissionId, Guid recordId, CancellationToken cancellationToken) =>
        db.MedicalRecords.AsNoTracking().SingleOrDefaultAsync(
            record => record.Id == recordId && record.AdmissionId == admissionId, cancellationToken);

    public async Task<IReadOnlyList<MedicalRecord>> ListAsync(
        Guid admissionId, CancellationToken cancellationToken) =>
        await db.MedicalRecords.AsNoTracking().Where(record => record.AdmissionId == admissionId)
            .OrderByDescending(record => record.CreatedAt).ThenByDescending(record => record.Id)
            .ToListAsync(cancellationToken);
}
