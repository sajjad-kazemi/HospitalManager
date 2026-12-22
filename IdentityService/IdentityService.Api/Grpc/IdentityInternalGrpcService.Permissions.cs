using Grpc.Core;
using HospitalManager.Contracts.Identity.V1;
using IdentityService.Infrastructure;
using IdentityService.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Api.Grpc;

public sealed partial class IdentityInternalGrpcService
{
    private static void RequireRoleAssignment(ServerCallContext context, ApplicationUser? target = null)
    {
        var caller = context.GetHttpContext().User;
        if (!caller.HasClaim(Permissions.Claim, "employees.assignRoles") ||
            (target != null && IsCaller(target, context) && !caller.IsInRole("Admin")))
            throw EmployeeFault(StatusCode.PermissionDenied, "Role assignment is restricted.");
    }

    private static void ProtectAdminGrant(ServerCallContext context, IEnumerable<string> roles)
    {
        if (roles.Contains("Admin") && !context.GetHttpContext().User.IsInRole("Admin"))
            throw EmployeeFault(StatusCode.PermissionDenied, "Only administrators can assign Admin.");
    }

    private async Task<RolePermissionSet> LoadSet(string role, CancellationToken ct)
    {
        if (!HospitalRoles.All.Contains(role) || role == HospitalRoles.Admin)
            throw EmployeeFault(StatusCode.InvalidArgument, "Choose an editable role.");
        return await (from item in hospitalIdentityDbContext.RolePermissionSets
                      join r in hospitalIdentityDbContext.Roles on item.RoleId equals r.Id
                      where r.Name == role select item).SingleAsync(ct);
    }

    [Authorize(Policy = "AdminOnly")]
    public override async Task<RolePermissionsReply> GetRolePermissions(RoleNameRequest request, ServerCallContext context)
    {
        var db = hospitalIdentityDbContext;
        var ct = context.CancellationToken;
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        var item = await LoadSet(request.Role, ct);
        var reply = new RolePermissionsReply { Role = request.Role, Version = item.Version.ToString() };
        reply.Permissions.AddRange(await db.RolePermissions.Where(row => row.RoleId == item.RoleId)
            .OrderBy(row => row.PermissionKey).Select(row => row.PermissionKey).ToArrayAsync(ct));
        await tx.CommitAsync(ct);
        return reply;
    }

    [Authorize(Policy = "AdminOnly")]
    public override async Task<RolePermissionsReply> SetRolePermissions(SetPermissionsRequest request, ServerCallContext context)
    {
        var keys = request.Permissions.ToHashSet(StringComparer.Ordinal);
        if (!Guid.TryParse(request.Version, out var version) || keys.Count != request.Permissions.Count ||
            keys.Except(Permissions.All).Any())
            throw EmployeeFault(StatusCode.InvalidArgument, "Invalid role settings.");
        var db = hospitalIdentityDbContext;
        var ct = context.CancellationToken;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var item = await LoadSet(request.Role, ct);
        var next = Guid.NewGuid();
        var updated = await db.RolePermissionSets.Where(row => row.RoleId == item.RoleId && row.Version == version)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.Version, next), ct);
        if (updated == 0) throw EmployeeFault(StatusCode.Aborted, "Role settings have changed.");
        await db.RolePermissions.Where(row => row.RoleId == item.RoleId).ExecuteDeleteAsync(ct);
        db.RolePermissions.AddRange(keys.Select(key => new RolePermission { RoleId = item.RoleId, PermissionKey = key }));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        var reply = new RolePermissionsReply { Role = request.Role, Version = next.ToString() };
        reply.Permissions.AddRange(keys.Order());
        return reply;
    }
}
