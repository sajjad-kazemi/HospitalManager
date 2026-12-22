using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using System.IdentityModel.Tokens.Jwt;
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
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
            || userId == Guid.Empty)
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
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
            || userId == Guid.Empty)
            return Unauthorized(new ProblemDetails { Status = 401, Title = "A valid employee identity is required." });

        return Ok(await admissionService.AssignDepartmentAsync(id, request, userId, cancellationToken));
    }
    [Authorize(Policy = "admissions.read")]
    [HttpPost("search")]
    [ValidateRequest(typeof(ListRequest))]
    [ProducesResponseType<PagedResult<AdmissionDetails>>(200)]
    public async Task<IActionResult> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        Ok(await admissionService.ListAsync(request, cancellationToken));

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
