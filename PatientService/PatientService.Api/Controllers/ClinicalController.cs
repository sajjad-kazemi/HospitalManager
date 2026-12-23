using System.ComponentModel.DataAnnotations;
using HospitalManager.Contracts.Identity.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientService.Application.Clinical;
using PatientService.Application.Pagination;

namespace PatientService.Api.Controllers;

[Authorize]
[Route("api")]
public sealed class ClinicalController(IClinicalQueries queries) : ApiControllerBase
{
    private bool Can(string permission) => User.HasClaim(Permissions.Claim, permission);

    private ClinicalAccess Access() => new(Can("admissions.read"), Can("records.read"),
        Can("transfers.read"), Can("discharges.read"));

    [HttpGet("dashboard")]
    public Task<DashboardCounts> Dashboard(CancellationToken ct) => queries.CountsAsync(Access(), ct);

    [Authorize(Policy = "patients.read")]
    [Authorize(Policy = "admissions.read")]
    [HttpPost("admissions/patient-summaries")]
    public Task<List<PatientSummary>> Summaries([FromBody, MinLength(1), MaxLength(100)] Guid[] ids,
        CancellationToken ct) => queries.PatientsAsync(ids, ct);

    [Authorize(Policy = "patients.read")]
    [HttpGet("patients/{id:guid}/timeline")]
    public Task<PagedResult<TimelineEvent>> Timeline(Guid id, CancellationToken ct,
        [FromQuery, Range(1, 1000000)] int pageNumber = 1, [FromQuery, Range(1, 100)] int pageSize = 20) =>
        queries.TimelineAsync(id, Access(), new PageRequest(pageNumber, pageSize), ct);
}
