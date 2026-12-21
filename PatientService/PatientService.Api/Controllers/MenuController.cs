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
        var destinations = new HashSet<string> { "departments" };
        if ((await authorization.AuthorizeAsync(User, "ReadClinical")).Succeeded)
            destinations.UnionWith(["patients", "admissions", "discharges"]);
        if ((await authorization.AuthorizeAsync(User, "ReadTransfers")).Succeeded)
            destinations.Add("transfers");
        if ((await authorization.AuthorizeAsync(User, "AdminOnly")).Succeeded)
        {
            destinations.Add("users");
            destinations.Add("menu");
        }
        var roles = User.FindAll("role").Select(claim => claim.Value).ToHashSet();
        return await menu.VisibleAsync(destinations, roles, cancellationToken);
    }

    [HttpGet("api/admin/menu-items")]
    [Authorize(Policy = "AdminOnly")]
    public Task<IReadOnlyList<MenuItemDetails>> ListAsync(CancellationToken cancellationToken) =>
        menu.ListAsync(cancellationToken);

    [HttpGet("api/admin/menu-items/destinations")]
    [Authorize(Policy = "AdminOnly")]
    public IReadOnlyList<MenuDestination> Destinations() => MenuDirectory.Destinations;

    [HttpPost("api/admin/menu-items")]
    [Authorize(Policy = "AdminOnly")]
    [ValidateRequest(typeof(CreateMenuItemRequest))]
    public async Task<ActionResult<MenuItemDetails>> CreateAsync(CreateMenuItemRequest request,
        CancellationToken cancellationToken)
    {
        var item = await menu.CreateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, item);
    }

    [HttpPut("api/admin/menu-items/{id}")]
    [Authorize(Policy = "AdminOnly")]
    [ValidateRequest(typeof(UpdateMenuItemRequest))]
    public Task<MenuItemDetails> UpdateAsync(string id, UpdateMenuItemRequest request,
        CancellationToken cancellationToken) => menu.UpdateAsync(id, request, cancellationToken);
}
