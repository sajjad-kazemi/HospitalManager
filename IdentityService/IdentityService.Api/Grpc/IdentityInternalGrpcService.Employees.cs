using System.Data;
using System.Security.Claims;
using Grpc.Core;
using HospitalManager.Contracts.Identity.V1;
using IdentityService.Infrastructure;
using IdentityService.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Api.Grpc;

public sealed partial class IdentityInternalGrpcService
{
    // The existing service-key interceptor also runs for this RPC.
    [AllowAnonymous]
    public override async Task<ValidateSessionReply> ValidateSession(
        ValidateSessionRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.UserId, out var id) ||
            !Guid.TryParse(request.SessionVersion, out var version))
            return new ValidateSessionReply();
        var reply = new ValidateSessionReply
        {
            Valid = await hospitalIdentityDbContext.Users.AnyAsync(
                user => user.Id == id && user.IsActive && user.SessionVersion == version,
                context.CancellationToken)
        };
        if (reply.Valid)
            reply.Permissions.AddRange(await permissions.EffectiveAsync(id, context.CancellationToken));
        return reply;
    }

    [Authorize(Policy = "employees.read")]
    public override async Task<ListEmployeesReply> ListEmployees(
        ListEmployeesRequest request, ServerCallContext context)
    {
        if (request.PageNumber is < 1 or > 1_000_000 || request.PageSize is < 1 or > 100 ||
            request.Search.Length > 100 || request.Status is not ("active" or "inactive" or "all") ||
            (request.Role.Length != 0 && !HospitalRoles.All.Contains(request.Role)))
            throw EmployeeFault(StatusCode.InvalidArgument, "Invalid employee filters.");

        var ct = context.CancellationToken;
        var query = hospitalIdentityDbContext.Users.AsNoTracking();
        if (request.Status != "all")
        {
            var active = request.Status == "active";
            query = query.Where(user => user.IsActive == active);
        }
        var search = request.Search.Trim();
        if (search.Length > 0)
            query = query.Where(user => user.FirstName.Contains(search) ||
                user.LastName.Contains(search) || (user.Email != null && user.Email.Contains(search)));
        if (request.Role.Length != 0)
            query = query.Where(user => hospitalIdentityDbContext.UserRoles.Any(link =>
                link.UserId == user.Id && hospitalIdentityDbContext.Roles.Any(role =>
                    role.Id == link.RoleId && role.Name == request.Role)));

        if (request.Sort.Length > 100 || request.NameContains.Length > 200 || request.EmailContains.Length > 200)
            throw EmployeeFault(StatusCode.InvalidArgument, "Invalid employee query.");
        if (request.NameContains.Length > 0)
            query = query.Where(u => (u.FirstName + " " + u.LastName).Contains(request.NameContains));
        if (request.EmailContains.Length > 0)
            query = query.Where(u => u.Email != null && u.Email.Contains(request.EmailContains));
        try
        {
            if (request.HasCreatedFrom)
            {
                var from = DateTimeOffset.FromUnixTimeMilliseconds(request.CreatedFrom);
                query = query.Where(u => u.CreatedAt >= from);
            }
            if (request.HasCreatedUntil)
            {
                var until = DateTimeOffset.FromUnixTimeMilliseconds(request.CreatedUntil);
                query = query.Where(u => u.CreatedAt < until);
            }
        }
        catch (ArgumentOutOfRangeException) { throw EmployeeFault(StatusCode.InvalidArgument, "Invalid date."); }
        IOrderedQueryable<ApplicationUser>? ordered = null;
        void Order<T>(System.Linq.Expressions.Expression<Func<ApplicationUser,T>> field, bool desc)
        {
            ordered = ordered is null
                ? desc ? query.OrderByDescending(field) : query.OrderBy(field)
                : desc ? ordered.ThenByDescending(field) : ordered.ThenBy(field);
        }
        var seen = new HashSet<string>();
        foreach (var part in (request.Sort == "" ? "createdAt:desc" : request.Sort).Split(','))
        {
            var pair = part.Split(':');
            if (pair.Length != 2 || !seen.Add(pair[0]) || pair[1] is not ("asc" or "desc"))
                throw EmployeeFault(StatusCode.InvalidArgument, "Invalid employee sort.");
            var desc = pair[1] == "desc";
            switch (pair[0])
            {
                case "name": Order(u => u.FirstName + " " + u.LastName, desc); break;
                case "email": Order(u => u.Email, desc); break;
                case "status": Order(u => u.IsActive, desc); break;
                case "createdAt": Order(u => u.CreatedAt, desc); break;
                default: throw EmployeeFault(StatusCode.InvalidArgument, "Invalid employee sort.");
            }
        }
        var count = await query.CountAsync(ct);
        var users = await ordered!.ThenBy(user => user.Id)
            .Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize).ToArrayAsync(ct);
        var ids = users.Select(user => user.Id).ToArray();
        var roles = await (from link in hospitalIdentityDbContext.UserRoles
                           join role in hospitalIdentityDbContext.Roles on link.RoleId equals role.Id
                           where ids.Contains(link.UserId) && role.Name != null
                           select new { link.UserId, role.Name }).ToListAsync(ct);
        var rolesByUser = roles.ToLookup(role => role.UserId, role => role.Name!);
        var result = new ListEmployeesReply { TotalCount = count };
        result.Items.AddRange(users.Select(user => Employee(user, rolesByUser[user.Id])));
        return result;
    }

    [Authorize(Policy = "employees.edit")]
    public override Task<EmployeeReply> UpdateEmployee(UpdateEmployeeRequest request, ServerCallContext context)
    {
        var email = request.Email.Trim();
        if (string.IsNullOrWhiteSpace(request.FirstName) || request.FirstName.Length > 100 ||
            string.IsNullOrWhiteSpace(request.LastName) || request.LastName.Length > 100 ||
            email.Length > 256 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email) ||
            request.Roles.Count > HospitalRoles.All.Length ||
            request.Roles.Any(role => !HospitalRoles.All.Contains(role)) ||
            request.Roles.Distinct().Count() != request.Roles.Count)
            throw EmployeeFault(StatusCode.InvalidArgument, "Invalid employee details.");

        return ModifyAsync(request.UserId, request.Version, context, async (user, currentRoles) =>
        {
            var newRoles = request.Roles.ToHashSet(StringComparer.Ordinal);
            if (!newRoles.SetEquals(currentRoles))
            {
                RequireRoleAssignment(context, user);
                ProtectAdminGrant(context, newRoles);
            }
            var removingAdmin = currentRoles.Contains(HospitalRoles.Admin) && !newRoles.Contains(HospitalRoles.Admin);
            var isBootstrap = IsBootstrap(user);
            if (isBootstrap && !string.Equals(email, user.Email, StringComparison.OrdinalIgnoreCase))
                throw EmployeeFault(StatusCode.FailedPrecondition, "The bootstrap administrator email is protected.");
            if (removingAdmin)
                await EnsureAdminCanBeChangedAsync(user, context);

            user.FirstName = request.FirstName.Trim();
            user.LastName = request.LastName.Trim();
            if (!string.Equals(user.Email, email, StringComparison.Ordinal))
                user.EmailConfirmed = false;
            user.Email = email;
            user.UserName = email;
            if (!newRoles.SetEquals(currentRoles))
                user.SessionVersion = Guid.NewGuid();

            EnsureEmployeeSaved(await userManager.UpdateAsync(user));
            var removed = currentRoles.Where(role => !newRoles.Contains(role)).ToArray();
            if (removed.Length > 0)
                EnsureEmployeeSaved(await userManager.RemoveFromRolesAsync(user, removed));
            var added = newRoles.Where(role => !currentRoles.Contains(role)).ToArray();
            if (added.Length > 0)
                EnsureEmployeeSaved(await userManager.AddToRolesAsync(user, added));
            return newRoles;
        });
    }

    [Authorize(Policy = "employees.deactivate")]
    public override Task<EmployeeReply> DeleteEmployee(ChangeEmployeeStatusRequest request, ServerCallContext context) =>
        SetActiveAsync(request, false, context);

    [Authorize(Policy = "employees.restore")]
    public override Task<EmployeeReply> RestoreEmployee(ChangeEmployeeStatusRequest request, ServerCallContext context) =>
        SetActiveAsync(request, true, context);

    private Task<EmployeeReply> SetActiveAsync(ChangeEmployeeStatusRequest request, bool active, ServerCallContext context) =>
        ModifyAsync(request.UserId, request.Version, context, async (user, roles) =>
        {
            if (user.IsActive == active)
                return roles;
            if (!active && (IsBootstrap(user) || IsCaller(user, context)))
                throw EmployeeFault(StatusCode.FailedPrecondition, "This account cannot be deactivated.");
            if (!active && roles.Contains(HospitalRoles.Admin))
                await EnsureAdminCanBeChangedAsync(user, context);
            user.IsActive = active;
            user.SessionVersion = Guid.NewGuid();
            EnsureEmployeeSaved(await userManager.UpdateAsync(user));
            return roles;
        });

    private async Task<EmployeeReply> ModifyAsync(string userId, string version, ServerCallContext context,
        Func<ApplicationUser, IList<string>, Task<IEnumerable<string>>> modify)
    {
        if (!Guid.TryParse(userId, out var id) || string.IsNullOrWhiteSpace(version) || version.Length > 100)
            throw EmployeeFault(StatusCode.InvalidArgument, "Invalid employee ID or version.");
        var ct = context.CancellationToken;
        try
        {
            // Protect the predicate used when removing the final active administrator.
            await using var tx = await hospitalIdentityDbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var user = await hospitalIdentityDbContext.Users.SingleOrDefaultAsync(row => row.Id == id, ct)
                ?? throw EmployeeFault(StatusCode.NotFound, "Employee not found.");
            if (user.ConcurrencyStamp != version)
                throw EmployeeFault(StatusCode.Aborted, "The employee was changed.");
            var originalRoles = await userManager.GetRolesAsync(user);
            if (originalRoles.Contains(HospitalRoles.Admin) && !context.GetHttpContext().User.IsInRole("Admin"))
                throw EmployeeFault(StatusCode.PermissionDenied, "Administrator account is protected.");
            var roles = await modify(user, originalRoles);
            await tx.CommitAsync(ct);
            return Employee(user, roles);
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw EmployeeFault(StatusCode.AlreadyExists, "This email is already in use.");
        }
        catch (Exception error) when (error is SqlException { Number: 1205 } ||
            error is DbUpdateException { InnerException: SqlException { Number: 1205 } })
        {
            throw EmployeeFault(StatusCode.Aborted, "The employee was changed concurrently.");
        }
    }

    private async Task EnsureAdminCanBeChangedAsync(ApplicationUser user, ServerCallContext context)
    {
        if (IsBootstrap(user) || IsCaller(user, context))
            throw EmployeeFault(StatusCode.FailedPrecondition, "The administrator account is protected.");

        var ct = context.CancellationToken;
        var otherAdminExists = await (from account in hospitalIdentityDbContext.Users
                                     join link in hospitalIdentityDbContext.UserRoles on account.Id equals link.UserId
                                     join role in hospitalIdentityDbContext.Roles on link.RoleId equals role.Id
                                     where account.Id != user.Id && account.IsActive && role.Name == HospitalRoles.Admin
                                     select account.Id).AnyAsync(ct);
        if (user.IsActive && !otherAdminExists)
            throw EmployeeFault(StatusCode.FailedPrecondition, "The last administrator must stay active.");
    }

    private bool IsBootstrap(ApplicationUser user) =>
        string.Equals(user.Email, configuration["BootstrapAdmin:Email"], StringComparison.OrdinalIgnoreCase);

    private static bool IsCaller(ApplicationUser user, ServerCallContext context) =>
        Guid.TryParse(context.GetHttpContext().User.FindFirstValue("sub"), out var actor) && actor == user.Id;

    private static EmployeeReply Employee(ApplicationUser user, IEnumerable<string> roles)
    {
        var reply = new EmployeeReply
        {
            UserId = user.Id.ToString(), FirstName = user.FirstName, LastName = user.LastName,
            Email = user.Email ?? "", CreatedAtUnixSeconds = user.CreatedAt.ToUnixTimeSeconds(),
            IsActive = user.IsActive, Version = user.ConcurrencyStamp ?? ""
        };
        reply.Roles.AddRange(roles.Order());
        return reply;
    }

    private static RpcException EmployeeFault(StatusCode code, string detail) => new(new Status(code, detail));

    private static void EnsureEmployeeSaved(IdentityResult result)
    {
        if (result.Succeeded)
            return;
        var status = result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName")
            ? StatusCode.AlreadyExists
            : result.Errors.Any(error => error.Code == "ConcurrencyFailure")
                ? StatusCode.Aborted : StatusCode.InvalidArgument;
        throw EmployeeFault(status, "The employee change could not be saved.");
    }
}
