using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientService.Api.Validation;
using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Application.Discharges;
namespace PatientService.Api.Controllers;

[Route("api/discharges")]
[Authorize(Policy = "ReadDischarges")]
public sealed class DischargesController(IDischargeService service) : ApiControllerBase
{
    [HttpPost]
    [Authorize(Policy = "RequestDischarges")]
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

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = "ApproveDischarges")]
    [ProducesResponseType<DischargeDetails>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> ApproveAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return Ok(await service.ApproveAsync(id, actor, cancellationToken));
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = "ApproveDischarges")]
    [ProducesResponseType<DischargeDetails>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> RejectAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return Ok(await service.RejectAsync(id, actor, cancellationToken));
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = "CompleteDischarges")]
    [ProducesResponseType<DischargeDetails>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> CompleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return Ok(await service.CompleteAsync(id, actor, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<DischargeDetails>(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var discharge = await service.GetAsync(id, cancellationToken);
        return discharge is null ? NotFound() : Ok(discharge);
    }

    [HttpPost("search")]
    [ValidateRequest(typeof(ListRequest))]
    [ProducesResponseType<PagedResult<DischargeDetails>>(200)]
    public async Task<IActionResult> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        Ok(await service.ListAsync(request, cancellationToken));

    [HttpGet("{id:guid}/history")]
    [ProducesResponseType<IReadOnlyList<DischargeHistoryDetails>>(200)]
    public async Task<IActionResult> HistoryAsync(Guid id, CancellationToken cancellationToken) =>
        Ok(await service.HistoryAsync(id, cancellationToken));

    private bool TryActor(out Guid actor) =>
        Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out actor) && actor != Guid.Empty;
}
