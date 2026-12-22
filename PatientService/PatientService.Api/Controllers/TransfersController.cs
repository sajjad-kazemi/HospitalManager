using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientService.Api.Validation;
using PatientService.Application.Filtering;
using PatientService.Application.Pagination;
using PatientService.Application.Transfers;
namespace PatientService.Api.Controllers;

[Route("api/transfers")]
public sealed class TransfersController(ITransferService service) : ApiControllerBase
{
    [Authorize(Policy = "transfers.request")]
    [HttpPost]
    [ValidateRequest(typeof(CreateTransferRequest))]
    [ProducesResponseType<TransferDetails>(201)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> RequestAsync(CreateTransferRequest request, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        var transfer = await service.RequestAsync(request, actor, cancellationToken);
        return CreatedAtAction("GetById", new { id = transfer.Id }, transfer);
    }

    [Authorize(Policy = "transfers.approve")]
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType<TransferDetails>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> ApproveAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return Ok(await service.ApproveAsync(id, actor, cancellationToken));
    }

    [Authorize(Policy = "transfers.reject")]
    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType<TransferDetails>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> RejectAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return Ok(await service.RejectAsync(id, actor, cancellationToken));
    }

    [Authorize(Policy = "transfers.complete")]
    [HttpPost("{id:guid}/complete")]
    [ProducesResponseType<TransferDetails>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> CompleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return Ok(await service.CompleteAsync(id, actor, cancellationToken));
    }

    [Authorize(Policy = "transfers.read")]
    [HttpGet("{id:guid}")]
    [ProducesResponseType<TransferDetails>(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var transfer = await service.GetAsync(id, cancellationToken);
        return transfer is null ? NotFound() : Ok(transfer);
    }

    [Authorize(Policy = "transfers.read")]
    [HttpPost("search")]
    [ValidateRequest(typeof(ListRequest))]
    [ProducesResponseType<PagedResult<TransferDetails>>(200)]
    public async Task<IActionResult> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        Ok(await service.ListAsync(request, cancellationToken));

    [Authorize(Policy = "transfers.read")]
    [HttpGet("{id:guid}/history")]
    [ProducesResponseType<IReadOnlyList<TransferHistoryDetails>>(200)]
    public async Task<IActionResult> HistoryAsync(Guid id, CancellationToken cancellationToken) =>
        Ok(await service.HistoryAsync(id, cancellationToken));

    private bool TryActor(out Guid actor) =>
        Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out actor) && actor != Guid.Empty;
}
