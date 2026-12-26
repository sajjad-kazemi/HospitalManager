using Microsoft.EntityFrameworkCore;
using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Application.Patients;
using PatientService.Domain.Entities;
using PatientService.Infrastructure.Filtering;
using PatientService.Infrastructure.Persistence;

namespace PatientService.Infrastructure.Patients;

public sealed class PatientRepository(PatientDbContext dbContext) : IPatientRepository
{
    private static readonly FilterFieldMap<Patient> FilterFields = new FilterFieldMap<Patient>()
        .Add("id", patient => patient.Id)
        .Add("name", patient => patient.FirstName + " " + patient.LastName)
        .Add("firstName", patient => patient.FirstName)
        .Add("lastName", patient => patient.LastName)
        .Add("nationalCode", patient => patient.NationalCode)
        .Add("birthDate", patient => patient.BirthDate)
        .Add("gender", patient => patient.Gender)
        .Add("createdAt", patient => patient.CreatedAt);

    public Task<bool> NationalCodeExistsAsync(string nationalCode, CancellationToken cancellationToken) =>
        dbContext.Patients.AnyAsync(patient => patient.NationalCode == nationalCode, cancellationToken);

    public Task<Patient?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Patients.SingleOrDefaultAsync(patient => patient.Id == id, cancellationToken);

    public Task<Patient?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Patients.AsNoTracking()
            .SingleOrDefaultAsync(patient => patient.Id == id, cancellationToken);

    public Task<PagedResult<Patient>> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        dbContext.Patients.AsNoTracking()
            .ApplyFilters(request.Filters, request.Match, FilterFields)
            .ApplySorting(request, FilterFields, "createdAt", "createdAt", "name", "firstName", "lastName", "nationalCode", "gender", "birthDate")
            .ThenByDescending(patient => patient.Id)
            .ToPagedResultAsync(new PageRequest(request.PageNumber, request.PageSize), cancellationToken);

    public void Add(Patient patient) => dbContext.Patients.Add(patient);
}
