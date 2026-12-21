using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
namespace PatientService.Application.Patients;

public interface IPatientRegistrationService
{
    Task<PagedResult<PatientDetails>> ListAsync(ListRequest request, CancellationToken cancellationToken);
    Task<PatientDetails> RegisterAsync(RegisterPatientRequest request, CancellationToken cancellationToken);
    Task<PatientDetails> UpdateAsync(Guid id, RegisterPatientRequest request, CancellationToken cancellationToken);
    Task<PatientDetails?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
