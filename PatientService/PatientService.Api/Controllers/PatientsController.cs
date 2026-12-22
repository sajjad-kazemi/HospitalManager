using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientService.Api.Validation;
using PatientService.Application.Patients;

namespace PatientService.Api.Controllers;

[Route("api/patients")]
public sealed class PatientsController(IPatientRegistrationService registrationService) : ApiControllerBase
{
    /// <summary>Searches patients using allowed field filters and paged results, newest first.</summary>
    [Authorize(Policy = "patients.read")]
    [HttpPost("search")]
    [ValidateRequest(typeof(ListRequest))]
    [ProducesResponseType<PagedResult<PatientDetails>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListAsync(
        [FromBody] ListRequest request, CancellationToken cancellationToken)
    {
        return Ok(await registrationService.ListAsync(request, cancellationToken));
    }
    [Authorize(Policy = "patients.create")]
    [HttpPost]
    [ValidateRequest(typeof(RegisterPatientRequest))]
    [ProducesResponseType<PatientDetails>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterAsync(
        RegisterPatientRequest request, CancellationToken cancellationToken)
    {
        var patient = await registrationService.RegisterAsync(request, cancellationToken);
        return CreatedAtAction("GetById", new { id = patient.Id }, patient);
    }

    /// <summary>Updates the patient's demographic information.</summary>
    [Authorize(Policy = "patients.edit")]
    [HttpPut("{id:guid}")]
    [ValidateRequest(typeof(RegisterPatientRequest))]
    [ProducesResponseType<PatientDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<PatientDetails> UpdateAsync(Guid id, RegisterPatientRequest request, CancellationToken cancellationToken)
        => registrationService.UpdateAsync(id, request, cancellationToken);

    [Authorize(Policy = "patients.read")]
    [HttpGet("{id:guid}")]
    [ProducesResponseType<PatientDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var patient = await registrationService.GetByIdAsync(id, cancellationToken);
        return patient is null ? NotFound() : Ok(patient);
    }
}
