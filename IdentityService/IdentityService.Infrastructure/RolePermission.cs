namespace IdentityService.Infrastructure;

public sealed class RolePermission
{
    public Guid RoleId { get; set; }
    public required string PermissionKey { get; set; }
}

public sealed class RolePermissionSet
{
    public Guid RoleId { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}
