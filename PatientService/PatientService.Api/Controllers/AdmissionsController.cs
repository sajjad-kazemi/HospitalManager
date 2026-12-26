using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientService.Api.Validation;
using PatientService.Application.Admissions;

namespace PatientService.Api.Controllers;

[Route("api/admissions")]
public sealed class AdmissionsController(IAdmissionService admissionService) : ApiControllerBase
{
    [Authorize(Policy = "admissions.create")]
    [HttpPost]
    [ValidateRequest(typeof(CreateAdmissionRequest))]
    [ProducesResponseType<AdmissionDetails>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAsync(
        CreateAdmissionRequest request, CancellationToken cancellationToken)
    {
        if (!TryActor(out var userId))
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "A valid employee identity is required."
            });

        var admission = await admissionService.CreateAsync(request, userId, cancellationToken);
        return CreatedAtAction("GetById", new { id = admission.Id }, admission);
    }

    [Authorize(Policy = "admissions.assign")]
    [HttpPost("{id:guid}/assign-department")]
    [ValidateRequest(typeof(AssignDepartmentRequest))]
    [ProducesResponseType<AdmissionDetails>(200)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> AssignDepartmentAsync(Guid id,
        AssignDepartmentRequest request, CancellationToken cancellationToken)
    {
        if (!TryActor(out var userId))
            return Unauthorized(new ProblemDetails { Status = 401, Title = "A valid employee identity is required." });

        return Ok(await admissionService.AssignDepartmentAsync(id, request, userId, cancellationToken));
    }
    [Authorize(Policy = "admissions.read")]
    [HttpPost("open-progress")]
    public Task<List<AdmissionProgress>> OpenProgressAsync(
        [FromBody, System.ComponentModel.DataAnnotations.MinLength(1), System.ComponentModel.DataAnnotations.MaxLength(100)]
        Guid[] patientIds, CancellationToken ct) =>
        admissionService.OpenProgressAsync(patientIds,
            User.HasClaim(HospitalManager.Contracts.Identity.V1.Permissions.Claim, "transfers.read"),
            User.HasClaim(HospitalManager.Contracts.Identity.V1.Permissions.Claim, "discharges.read"), ct);

    [Authorize(Policy = "admissions.read")]
    [HttpPost("search")]
    [ValidateRequest(typeof(ListRequest))]
    [ProducesResponseType<PagedResult<AdmissionDetails>>(200)]
    public async Task<IActionResult> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        CanQueryRelatedFields(request) ? Ok(await admissionService.ListAsync(request, cancellationToken)) : Forbid();

    [Authorize(Policy = "admissions.read")]
    [HttpGet("{id:guid}/history")]
    [ProducesResponseType<IReadOnlyList<AdmissionHistoryDetails>>(200)]
    public async Task<IActionResult> HistoryAsync(Guid id, CancellationToken cancellationToken) =>
        Ok(await admissionService.HistoryAsync(id, cancellationToken));
    [Authorize(Policy = "admissions.read")]
    [HttpGet("{id:guid}")]
    [ProducesResponseType<AdmissionDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var admission = await admissionService.GetByIdAsync(id, cancellationToken);
        return admission is null ? NotFound() : Ok(admission);
    }
}
