using Grpc.Core;
using Grpc.Core.Interceptors;
using HospitalManager.Auditing;
using HospitalManager.Contracts.Identity.V1;
using IdentityService.Infrastructure;
using IdentityService.Infrastructure.Identity;

namespace IdentityService.Api.Grpc;

public sealed class AuditInterceptor(AuditWriter<HospitalIdentityDbContext> writer) : Interceptor
{
    public static readonly object LoginActor = new();

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        var http = context.GetHttpContext();
        var result = StatusCode.Internal;
        string? target = request switch
        {
            GetEmployeeRequest r => r.UserId,
            AssignRoleRequest r => r.UserId,
            UpdateEmployeeRequest r => r.UserId,
            ChangeEmployeeStatusRequest r => r.UserId,
            ValidateSessionRequest r => r.UserId,
            _ => null
        };
        target = Guid.TryParse(target, out var id) ? id.ToString() : null;
        try
        {
            var reply = await continuation(request, context);
            result = context.Status.StatusCode;
            switch (reply)
            {
                case EmployeeReply employee:
                    target = employee.UserId + ":" + string.Join(",", employee.Roles.Where(HospitalRoles.All.Contains));
                    break;
                case ListEmployeesReply list:
                    target = string.Join(",", list.Items.Select(item => item.UserId));
                    break;
                case RolePermissionsReply settings:
                    target = settings.Role + ":" + string.Join(",", settings.Permissions);
                    break;
                case ValidateSessionReply { Valid: false }:
                    result = StatusCode.Unauthenticated;
                    break;
            }
            return reply;
        }
        catch (RpcException error)
        {
            result = error.StatusCode;
            throw;
        }
        catch (OperationCanceledException)
        {
            result = StatusCode.Cancelled;
            throw;
        }
        finally
        {
            // Successful session probes are already represented by the public request.
            if (request is not ValidateSessionRequest || result != StatusCode.OK)
                await writer.AppendAsync(new AuditEntry
                {
                    ActorId = request is LoginRequest ? http.Items[LoginActor] as Guid? :
                        Guid.TryParse(http.User.FindFirst("sub")?.Value, out var actor) ? actor : null,
                    TraceId = AuditEntry.Trace(),
                    Operation = context.Method.Split('/')[^1],
                    Result = result.ToString(),
                    Targets = target
                });
        }
    }
}
