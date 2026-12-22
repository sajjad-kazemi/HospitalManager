using Grpc.Core;
using HospitalManager.Contracts.Identity.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PatientService.Api.Controllers;

public sealed record RolePermissionsInput(string Version, string[] Permissions);

[Authorize(Policy = "AdminOnly")]
[Route("api/admin")]
public sealed class PermissionsController(IdentityInternal.IdentityInternalClient identity, IConfiguration configuration) : ApiControllerBase
{
    [HttpGet("permissions")]
    public IActionResult Catalog() => Ok(Permissions.All);

    private CallOptions Options(CancellationToken ct) => new(
        headers: new Metadata { { "x-service-key", configuration["InternalGrpc:ServiceKey"]! },
            { "authorization", Request.Headers.Authorization.ToString() } },
        deadline: DateTime.UtcNow.AddSeconds(5), cancellationToken: ct);

    private static object Details(RolePermissionsReply reply) =>
        new { reply.Role, reply.Version, Permissions = reply.Permissions.ToArray() };

    [HttpGet("roles/{role}/permissions")]
    public async Task<IActionResult> GetAsync(string role, CancellationToken ct) =>
        Ok(Details(await identity.GetRolePermissionsAsync(new RoleNameRequest { Role = role }, Options(ct))));

    [HttpPut("roles/{role}/permissions")]
    public async Task<IActionResult> UpdateAsync(string role, RolePermissionsInput input, CancellationToken ct)
    {
        if (input.Permissions is null || input.Permissions.Any(key => key is null) || string.IsNullOrEmpty(input.Version))
            return BadRequest();
        var request = new SetPermissionsRequest { Role = role, Version = input.Version };
        request.Permissions.AddRange(input.Permissions);
        return Ok(Details(await identity.SetRolePermissionsAsync(request, Options(ct))));
    }
}
