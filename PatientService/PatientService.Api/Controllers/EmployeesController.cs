using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientService.Application.Employees;
using PatientService.Api.Validation;

namespace PatientService.Api.Controllers;

[Route("api/employees")]
public sealed class EmployeesController(IEmployeeDirectory employeeDirectory) : ApiControllerBase
{
    [Authorize(Policy = "employees.read")]
    [HttpGet]
    [ValidateRequest(typeof(ListEmployeesQuery))]
    public Task<PatientService.Application.Pagination.PagedResult<EmployeeDetails>> ListAsync(
        [FromQuery] ListEmployeesQuery query, CancellationToken cancellationToken) =>
        employeeDirectory.ListAsync(query, Request.Headers.Authorization.ToString(), cancellationToken);

    [Authorize(Policy = "employees.edit")]
    [HttpPut("{id:guid}")]
    [ValidateRequest(typeof(UpdateEmployeeRequest))]
    public Task<EmployeeDetails> UpdateAsync(Guid id, UpdateEmployeeRequest request, CancellationToken cancellationToken) =>
        employeeDirectory.UpdateAsync(id, request, Request.Headers.Authorization.ToString(), cancellationToken);

    [Authorize(Policy = "employees.deactivate")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id, [FromQuery] string? version, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(version) || version.Length > 100)
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["version"] = ["An employee version is required."]
            }) { Status = 400 });
        return Ok(await employeeDirectory.SetActiveAsync(id, version, false,
            Request.Headers.Authorization.ToString(), cancellationToken));
    }

    [Authorize(Policy = "employees.restore")]
    [HttpPost("{id:guid}/restore")]
    [ValidateRequest(typeof(RestoreEmployeeRequest))]
    public Task<EmployeeDetails> RestoreAsync(Guid id, RestoreEmployeeRequest request, CancellationToken cancellationToken) =>
        employeeDirectory.SetActiveAsync(id, request.Version, true, Request.Headers.Authorization.ToString(), cancellationToken);

    [Authorize(Policy = "employees.read")]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var employee = await employeeDirectory.GetByIdAsync(
            id, Request.Headers.Authorization.ToString(), cancellationToken);
        return employee is null ? NotFound() : Ok(employee);
    }

    [Authorize(Policy = "employees.create")]
    [HttpPost]
    [ValidateRequest(typeof(CreateEmployeeRequest))]
    public async Task<IActionResult> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var employee = await employeeDirectory.CreateAsync(
            request, Request.Headers.Authorization.ToString(), cancellationToken);
        return CreatedAtAction("GetById", new { id = employee.Id }, employee);
    }

    [Authorize(Policy = "employees.assignRoles")]
    [HttpPost("{id:guid}/roles")]
    [ValidateRequest(typeof(AssignEmployeeRoleRequest))]
    public async Task<IActionResult> AssignRoleAsync(Guid id, AssignEmployeeRoleRequest request, CancellationToken cancellationToken)
    {
        var employee = await employeeDirectory.AssignRoleAsync(
            id, request, Request.Headers.Authorization.ToString(), cancellationToken);
        return Ok(employee);
    }
}
