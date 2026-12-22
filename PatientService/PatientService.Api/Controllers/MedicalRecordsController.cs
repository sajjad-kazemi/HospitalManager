using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientService.Api.Validation;
using PatientService.Application.MedicalRecords;

namespace PatientService.Api.Controllers;

[Route("api/admissions/{admissionId:guid}/medical-records")]
public sealed class MedicalRecordsController(IMedicalRecordService service) : ApiControllerBase
{
    [Authorize(Policy = "records.create")]
    [HttpPost]
    [ValidateRequest(typeof(CreateMedicalRecordRequest))]
    [ProducesResponseType<MedicalRecordDetails>(201)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> CreateAsync(Guid admissionId,
        CreateMedicalRecordRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
            || userId == Guid.Empty)
            return Unauthorized(new ProblemDetails { Status = 401, Title = "A valid employee identity is required." });

        var record = await service.CreateAsync(admissionId, request, userId, cancellationToken);
        return CreatedAtAction("GetById", new { admissionId, recordId = record.Id }, record);
    }

    [Authorize(Policy = "records.read")]
    [HttpGet("{recordId:guid}")]
    [ProducesResponseType<MedicalRecordDetails>(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetByIdAsync(
        Guid admissionId, Guid recordId, CancellationToken cancellationToken)
    {
        var record = await service.GetByIdAsync(admissionId, recordId, cancellationToken);
        return record is null ? NotFound() : Ok(record);
    }

    [Authorize(Policy = "records.read")]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MedicalRecordDetails>>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<IActionResult> ListAsync(Guid admissionId, CancellationToken cancellationToken) =>
        Ok(await service.ListAsync(admissionId, cancellationToken));
}
