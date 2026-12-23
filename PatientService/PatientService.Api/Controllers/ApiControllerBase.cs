using Microsoft.AspNetCore.Mvc;

namespace PatientService.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected bool TryActor(out Guid actor) =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out actor) && actor != Guid.Empty;
}
