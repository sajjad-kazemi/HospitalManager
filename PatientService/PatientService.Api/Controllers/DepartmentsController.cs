using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientService.Application.Departments;

namespace PatientService.Api.Controllers;

[Route("api/departments")]
[Authorize]
public sealed class DepartmentsController(IDepartmentDirectory departments) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DepartmentDetails>>(200)]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken) =>
        Ok(await departments.ListAsync(cancellationToken));
}
