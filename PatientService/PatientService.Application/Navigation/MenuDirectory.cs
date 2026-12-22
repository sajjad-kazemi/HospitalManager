using PatientService.Application.Errors;
using PatientService.Application.Persistence;
using PatientService.Domain.Entities;

namespace PatientService.Application.Navigation;

public sealed record MenuLink(string Id, string Title, string Path);
public sealed record MenuItemDetails(string Id, string Title, string Path, int SortOrder,
    bool IsVisible, IReadOnlyList<string> Roles, string Version, bool IsProtected);
public sealed record MenuDestination(string Id, string Path);
public sealed record CreateMenuItemRequest(string Destination, string Title, int SortOrder,
    bool IsVisible, IReadOnlyList<string> Roles);

public sealed record UpdateMenuItemRequest(string Title, int SortOrder, bool IsVisible,
    IReadOnlyList<string> Roles, string Version);

public interface IMenuRepository
{
    Task<IReadOnlyList<MenuItem>> ListAsync(CancellationToken cancellationToken);
    Task<MenuItem?> GetForUpdateAsync(string id, CancellationToken cancellationToken);
    void Add(MenuItem item);
    void TrackVersionCheckedUpdate(MenuItem item);
}

public sealed class MenuDirectory(IMenuRepository menu, IUnitOfWork work)
{
    public const string ProtectedItem = "menu";
    public static IReadOnlyList<MenuDestination> Destinations { get; } =
        Array.AsReadOnly(new MenuDestination[]
        {
            new("patients", "/patients"),
            new("admissions", "/admissions"),
            new("transfers", "/transfers"),
            new("discharges", "/discharges"),
            new("departments", "/departments"),
            new("users", "/admin/users"),
            new("permissions", "/admin/permissions"),
            new("menu", "/admin/menu")
        });

    public async Task<IReadOnlyList<MenuLink>> VisibleAsync(
        IReadOnlySet<string> allowedDestinations, IReadOnlySet<string> roles, CancellationToken cancellationToken)
    {
        var items = await menu.ListAsync(cancellationToken);
        return items.Where(item => allowedDestinations.Contains(item.Destination) &&
                ((item.Id is ProtectedItem or "permissions" && roles.Contains("Admin")) || (item.IsVisible && item.Roles.Any(role => roles.Contains(role.Role)))))
            .Select(item => new MenuLink(item.Id, item.Title, Path(item.Destination))).ToArray();
    }

    public async Task<IReadOnlyList<MenuItemDetails>> ListAsync(CancellationToken cancellationToken) =>
        (await menu.ListAsync(cancellationToken)).Select(Map).ToArray();

    public async Task<MenuItemDetails> CreateAsync(CreateMenuItemRequest request,
        CancellationToken cancellationToken)
    {
        var item = new MenuItem
        {
            Id = Guid.NewGuid().ToString("N"),
            Destination = request.Destination,
            Title = request.Title.Trim(),
            SortOrder = request.SortOrder,
            IsVisible = request.IsVisible
        };
        foreach (var role in request.Roles)
            item.Roles.Add(new MenuItemRole { MenuItemId = item.Id, Role = role });

        menu.Add(item);
        await work.SaveChangesAsync(cancellationToken);
        return Map(item);
    }

    public async Task<MenuItemDetails> UpdateAsync(string id, UpdateMenuItemRequest request,
        CancellationToken cancellationToken)
    {
        var item = await menu.GetForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException("Menu item not found.");
        if (Convert.ToBase64String(item.RowVersion) != request.Version)
            throw new ConflictException("The menu item was changed.");
        if (id is ProtectedItem or "permissions" && (!request.IsVisible ||
            request.Roles.Count != 1 || request.Roles[0] != "Admin"))
            throw new ConflictException("Menu administration must remain available to administrators.");

        item.Title = request.Title.Trim();
        item.SortOrder = request.SortOrder;
        item.IsVisible = request.IsVisible;
        foreach (var role in item.Roles.Where(role => !request.Roles.Contains(role.Role)).ToArray())
            item.Roles.Remove(role);
        foreach (var role in request.Roles.Where(role => !item.Roles.Any(existing => existing.Role == role)))
            item.Roles.Add(new MenuItemRole { MenuItemId = item.Id, Role = role });

        menu.TrackVersionCheckedUpdate(item);
        await work.SaveChangesAsync(cancellationToken);
        return Map(item);
    }

    private static MenuItemDetails Map(MenuItem item) => new(item.Id, item.Title, Path(item.Destination),
        item.SortOrder, item.IsVisible, item.Roles.Select(role => role.Role).Order().ToArray(),
        Convert.ToBase64String(item.RowVersion), item.Id is ProtectedItem or "permissions");

    private static string Path(string destination) =>
        Destinations.Single(target => target.Id == destination).Path;
}
