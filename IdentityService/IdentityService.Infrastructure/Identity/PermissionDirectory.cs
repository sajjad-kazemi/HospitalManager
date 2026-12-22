using HospitalManager.Contracts.Identity.V1;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Identity;

public sealed class PermissionDirectory(HospitalIdentityDbContext db)
{
    public static string[] Defaults(string role) => role switch
    {
        "Receptionist" => ["patients.read", "patients.create", "patients.edit", "admissions.read", "admissions.create", "admissions.assign", "discharges.read", "discharges.complete", "departments.read"],
        "Doctor" => ["patients.read", "admissions.read", "records.read", "records.create", "transfers.read", "transfers.approve", "transfers.reject", "discharges.read", "discharges.approve", "discharges.reject", "departments.read"],
        "Nurse" => ["patients.read", "admissions.read", "transfers.read", "transfers.request", "transfers.complete", "discharges.read", "discharges.request", "departments.read"],
        _ => []
    };

    public async Task<string[]> EffectiveAsync(Guid userId, CancellationToken ct)
    {
        var roles = db.UserRoles.Where(row => row.UserId == userId);
        if (await roles.Join(db.Roles, link => link.RoleId, role => role.Id,
            (_, role) => role.Name).AnyAsync(name => name == HospitalRoles.Admin, ct))
            return Permissions.All;
        return await db.RolePermissions.Where(grant => roles.Any(role => role.RoleId == grant.RoleId))
            .Select(grant => grant.PermissionKey).Distinct().ToArrayAsync(ct);
    }
}
