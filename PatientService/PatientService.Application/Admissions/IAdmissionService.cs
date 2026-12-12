namespace PatientService.Application.Admissions;

public interface IAdmissionService
{
    Task<AdmissionDetails> CreateAsync(
        CreateAdmissionRequest request, Guid performedByUserId, CancellationToken cancellationToken);
    Task<AdmissionDetails> AssignDepartmentAsync(Guid id, AssignDepartmentRequest request,
        Guid performedByUserId, CancellationToken cancellationToken);
    Task<AdmissionDetails?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
