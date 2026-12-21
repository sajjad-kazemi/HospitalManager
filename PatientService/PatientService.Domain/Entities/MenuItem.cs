namespace PatientService.Domain.Entities;

public sealed class MenuItem
{
    public string Id { get; set; } = "";
    public string Destination { get; set; } = "";
    public string Title { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsVisible { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public ICollection<MenuItemRole> Roles { get; set; } = [];
}

public sealed class MenuItemRole
{
    public string MenuItemId { get; set; } = "";
    public string Role { get; set; } = "";
}
