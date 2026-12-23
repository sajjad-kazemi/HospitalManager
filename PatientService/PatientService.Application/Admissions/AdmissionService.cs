using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Application.Departments;
using PatientService.Application.Errors;
using PatientService.Application.Patients;
using PatientService.Application.Persistence;
using PatientService.Domain.Entities;
using PatientService.Domain.Enums;

namespace PatientService.Application.Admissions;

public sealed class AdmissionService(
    IPatientRepository patientRepository,
    IAdmissionRepository admissionRepository,
    IUnitOfWork unitOfWork,
    IDepartmentDirectory departments) : IAdmissionService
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

    public async Task<AdmissionDetails> AssignDepartmentAsync(Guid id,
        AssignDepartmentRequest request, Guid performedByUserId, CancellationToken cancellationToken)
    {
        var admission = await admissionRepository.GetForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException("Admission not found.");
        if (admission.Status != AdmissionStatus.Draft)
            throw new ConflictException("Only a Draft admission can be activated.");
        if (!await departments.ExistsAsync(request.DepartmentId, cancellationToken))
            throw new NotFoundException("Department not found.");
        if (!await admissionRepository.HasMedicalRecordAsync(id, cancellationToken))
            throw new ConflictException("A medical record is required before department assignment.");

        admission.DepartmentId = request.DepartmentId;
        admission.Status = AdmissionStatus.Active;
        admissionRepository.AddHistory(new ProcessHistory
        {
            ProcessType = ProcessType.Admission,
            ProcessId = admission.Id,
            Step = "AssignDepartment",
            FromStatus = AdmissionStatus.Draft.ToString(),
            ToStatus = AdmissionStatus.Active.ToString(),
            PerformedByUserId = performedByUserId
        });
        // The tracked RowVersion prevents two requests from activating the same Draft.
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(admission);
    }
    public Task<List<AdmissionProgress>> OpenProgressAsync(Guid[] patientIds, bool showTransfers, bool showDischarges, CancellationToken ct) =>
        admissionRepository.OpenProgressAsync(patientIds, showTransfers, showDischarges, ct);

    public async Task<PagedResult<AdmissionDetails>> ListAsync(ListRequest request, CancellationToken cancellationToken)
    {
        var page = await admissionRepository.ListAsync(request, cancellationToken);
        return new(page.Items.Select(Map).ToArray(), page.PageNumber, page.PageSize, page.TotalCount);
    }

    public async Task<IReadOnlyList<AdmissionHistoryDetails>> HistoryAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await admissionRepository.GetByIdAsync(id, cancellationToken) is null)
            throw new NotFoundException("Admission not found.");
        var history = await admissionRepository.HistoryAsync(id, cancellationToken);
        return history.Select(h => new AdmissionHistoryDetails(h.Id, h.Step, h.FromStatus,
            h.ToStatus, h.PerformedByUserId, h.PerformedAt)).ToArray();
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
