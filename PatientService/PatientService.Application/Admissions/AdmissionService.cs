using PatientService.Application.Patients;
using PatientService.Application.Persistence;
using PatientService.Domain.Entities;
using PatientService.Domain.Enums;

namespace PatientService.Application.Admissions;

public sealed class AdmissionService(
    IPatientRepository patientRepository,
    IAdmissionRepository admissionRepository,
    IUnitOfWork unitOfWork) : IAdmissionService
{
    public async Task<AdmissionDetails> CreateAsync(
        CreateAdmissionRequest request,
        Guid performedByUserId,
        CancellationToken cancellationToken)
    {
        await CheckEligibilityAsync(request.PatientId, cancellationToken);

        var admission = new Admission
        {
            PatientId = request.PatientId,
            CreatedByUserId = performedByUserId,
            RoomNumber = request.RoomNumber?.Trim(),
            BedNumber = request.BedNumber?.Trim(),
            Status = AdmissionStatus.Draft,
            DepartmentId = null
        };

        var history = CreateHistory(admission, performedByUserId);

        admissionRepository.Add(admission);
        admissionRepository.AddHistory(history);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(admission);
    }

    public async Task<AdmissionDetails?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var admission = await admissionRepository.GetByIdAsync(id, cancellationToken);
        return admission is null ? null : Map(admission);
    }

    private async Task CheckEligibilityAsync(Guid patientId, CancellationToken cancellationToken)
    {
        var patient = await patientRepository.GetByIdAsync(patientId, cancellationToken);
        if (patient is null)
        {
            throw new Errors.NotFoundException("Patient not found.");
        }
        if (await admissionRepository.HasOpenAdmissionAsync(patientId, cancellationToken))
        {
            throw new Errors.ConflictException("Patient already has an open admission");
        }
    }

    private static ProcessHistory CreateHistory(Admission admission, Guid performedByUserId)
    {
        var processHistory = new ProcessHistory()
        {
            ProcessType = ProcessType.Admission,
            ProcessId = admission.Id,
            Step = "CreateAdmission",
            FromStatus = null,
            ToStatus = admission.Status.ToString(),
            PerformedByUserId = performedByUserId,
        };
        return processHistory;
    }

    private static AdmissionDetails Map(Admission admission) =>
        new(admission.Id, admission.PatientId, admission.DepartmentId,
            admission.AdmissionDate, admission.DischargeDate,
            admission.RoomNumber, admission.BedNumber, admission.Status,
            admission.CreatedByUserId, admission.CreatedAt);
}
