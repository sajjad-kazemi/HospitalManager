using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientService.Api.Validation;
using PatientService.Application.Navigation;

namespace PatientService.Api.Controllers;

[Authorize]
public sealed class MenuController(MenuDirectory menu, IAuthorizationService authorization) : ApiControllerBase
{
    [HttpGet("api/menu")]
    public async Task<IReadOnlyList<MenuLink>> GetAsync(CancellationToken cancellationToken)
    {
        var destinations = new HashSet<string>();
        foreach (var (target, permission) in new[] { ("patients","patients.read"), ("admissions","admissions.read"),
            ("transfers","transfers.read"), ("discharges","discharges.read"), ("departments","departments.read"),
            ("users","employees.read"), ("menu","menu.manage"), ("permissions","AdminOnly") })
            if ((await authorization.AuthorizeAsync(User, permission)).Succeeded)
                destinations.Add(target);
        var roles = User.FindAll("role").Select(claim => claim.Value).ToHashSet();
        return await menu.VisibleAsync(destinations, roles, cancellationToken);
    }

    [HttpGet("api/admin/menu-items")]
    [Authorize(Policy = "menu.manage")]
    public Task<IReadOnlyList<MenuItemDetails>> ListAsync(CancellationToken cancellationToken) =>
        menu.ListAsync(cancellationToken);

    [HttpGet("api/admin/menu-items/destinations")]
    [Authorize(Policy = "menu.manage")]
    public IReadOnlyList<MenuDestination> Destinations() => MenuDirectory.Destinations;

    [HttpPost("api/admin/menu-items")]
    [Authorize(Policy = "menu.manage")]
    [ValidateRequest(typeof(CreateMenuItemRequest))]
    public async Task<ActionResult<MenuItemDetails>> CreateAsync(CreateMenuItemRequest request,
        CancellationToken cancellationToken)
    {
        var item = await menu.CreateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, item);
    }

    [HttpPut("api/admin/menu-items/{id}")]
    [Authorize(Policy = "menu.manage")]
    [ValidateRequest(typeof(UpdateMenuItemRequest))]
    public Task<MenuItemDetails> UpdateAsync(string id, UpdateMenuItemRequest request,
        CancellationToken cancellationToken) => menu.UpdateAsync(id, request, cancellationToken);
}
