using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientService.Api.Validation;
using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Application.Discharges;
namespace PatientService.Api.Controllers;

[Route("api/discharges")]
public sealed class DischargesController(IDischargeService service) : ApiControllerBase
{
    [Authorize(Policy = "discharges.request")]
    [HttpPost]
    [ValidateRequest(typeof(CreateDischargeRequest))]
    [ProducesResponseType<DischargeDetails>(201)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> RequestAsync(CreateDischargeRequest request, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        var discharge = await service.RequestAsync(request, actor, cancellationToken);
        return CreatedAtAction("GetById", new { id = discharge.Id }, discharge);
    }

    [Authorize(Policy = "discharges.approve")]
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType<DischargeDetails>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> ApproveAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return Ok(await service.ApproveAsync(id, actor, cancellationToken));
    }

    [Authorize(Policy = "discharges.reject")]
    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType<DischargeDetails>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> RejectAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return Ok(await service.RejectAsync(id, actor, cancellationToken));
    }

    [Authorize(Policy = "discharges.complete")]
    [HttpPost("{id:guid}/complete")]
    [ProducesResponseType<DischargeDetails>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> CompleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return Ok(await service.CompleteAsync(id, actor, cancellationToken));
    }

    [Authorize(Policy = "discharges.read")]
    [HttpGet("{id:guid}")]
    [ProducesResponseType<DischargeDetails>(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var discharge = await service.GetAsync(id, cancellationToken);
        return discharge is null ? NotFound() : Ok(discharge);
    }

    [Authorize(Policy = "discharges.read")]
    [HttpPost("search")]
    [ValidateRequest(typeof(ListRequest))]
    [ProducesResponseType<PagedResult<DischargeDetails>>(200)]
    public async Task<IActionResult> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        Ok(await service.ListAsync(request, cancellationToken));

    [Authorize(Policy = "discharges.read")]
    [HttpGet("{id:guid}/history")]
    [ProducesResponseType<IReadOnlyList<DischargeHistoryDetails>>(200)]
    public async Task<IActionResult> HistoryAsync(Guid id, CancellationToken cancellationToken) =>
        Ok(await service.HistoryAsync(id, cancellationToken));

    private bool TryActor(out Guid actor) =>
        Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out actor) && actor != Guid.Empty;
}
