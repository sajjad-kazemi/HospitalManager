using Microsoft.AspNetCore.Mvc;

namespace PatientService.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected bool CanQueryRelatedFields(PatientService.Application.Filtering.ListRequest request)
    {
        bool Can(string key) => User.HasClaim(HospitalManager.Contracts.Identity.V1.Permissions.Claim, key);
        var keys = (request.Sort ?? []).Select(x => x?.Col)
            .Concat(request.Filters.Select(x => x.Col)).Concat(request.ColumnFilters.Select(x => x.Col));
        return keys.All(key => key?.ToLowerInvariant() switch
        {
            "patientname" => Can("patients.read") && Can("admissions.read"),
            "departmentname" => Can("departments.read") && (this is not DischargesController || Can("admissions.read")),
            _ => true
        });
    }

    protected bool TryActor(out Guid actor) =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out actor) && actor != Guid.Empty;
}
