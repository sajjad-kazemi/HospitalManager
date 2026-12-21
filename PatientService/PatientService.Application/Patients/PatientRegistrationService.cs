using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Application.Errors;
using PatientService.Application.Persistence;
using PatientService.Domain.Entities;

namespace PatientService.Application.Patients;

public sealed class PatientRegistrationService(
    IPatientRepository patientRepository,
    IUnitOfWork unitOfWork) : IPatientRegistrationService
{
    public async Task<PatientDetails> RegisterAsync(
        RegisterPatientRequest request, CancellationToken cancellationToken)
    {
        var nationalCode = request.NationalCode.Trim();
        if (await patientRepository.NationalCodeExistsAsync(nationalCode, cancellationToken))
            throw new ConflictException("A patient with this national code already exists.");

        var patient = new Patient();
        ApplyDetails(patient, request);
        patientRepository.Add(patient);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(patient);
    }

    public async Task<PatientDetails> UpdateAsync(Guid id, RegisterPatientRequest request, CancellationToken cancellationToken)
    {
        var patient = await patientRepository.GetForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException("Patient not found.");
        ApplyDetails(patient, request);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(patient);
    }

    private static void ApplyDetails(Patient patient, RegisterPatientRequest request)
    {
        patient.FirstName = request.FirstName.Trim();
        patient.LastName = request.LastName.Trim();
        patient.NationalCode = request.NationalCode.Trim();
        patient.BirthDate = request.BirthDate;
        patient.Gender = request.Gender;
    }

    public async Task<PatientDetails?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var patient = await patientRepository.GetByIdAsync(id, cancellationToken);
        return patient is null ? null : Map(patient);
    }

    public async Task<PagedResult<PatientDetails>> ListAsync(
        ListRequest request, CancellationToken cancellationToken)
    {
        var page = await patientRepository.ListAsync(request, cancellationToken);
        return new(page.Items.Select(Map).ToArray(), page.PageNumber, page.PageSize, page.TotalCount);
    }
    private static PatientDetails Map(Patient patient) =>
        new(patient.Id, patient.FirstName, patient.LastName, patient.NationalCode,
            patient.BirthDate, patient.Gender, patient.CreatedAt);
}
