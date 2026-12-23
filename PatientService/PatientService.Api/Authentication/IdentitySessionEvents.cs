using Grpc.Core;
using HospitalManager.Contracts.Identity.V1;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace PatientService.Api.Authentication;

public sealed class IdentitySessionEvents(
    IdentityInternal.IdentityInternalClient identity, IConfiguration configuration,
    ILogger<IdentitySessionEvents> logger) : JwtBearerEvents
{
    private static readonly object SessionCheckFailed = new();

    public override async Task TokenValidated(TokenValidatedContext context)
    {
        if (context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            return;

        var user = context.Principal;
        if (!Guid.TryParse(user?.FindFirst("sub")?.Value, out var userId) ||
            !Guid.TryParse(user?.FindFirst("session_version")?.Value, out var version))
        {
            context.Fail("A current session is required.");
            return;
        }

        var key = configuration["InternalGrpc:ServiceKey"]
            ?? throw new InvalidOperationException("Missing InternalGrpc:ServiceKey.");
        try
        {
            var reply = await identity.ValidateSessionAsync(new ValidateSessionRequest
                {
                    UserId = userId.ToString(), SessionVersion = version.ToString()
                },
                headers: new Metadata { { "x-service-key", key } },
                deadline: DateTime.UtcNow.AddSeconds(3),
                cancellationToken: context.HttpContext.RequestAborted);
            if (!reply.Valid)
                context.Fail("The session is no longer valid.");
            else if (user!.Identity is System.Security.Claims.ClaimsIdentity claims)
                foreach (var keyName in reply.Permissions)
                    claims.AddClaim(new System.Security.Claims.Claim(Permissions.Claim, keyName));
        }
        catch (RpcException) when (context.HttpContext.RequestAborted.IsCancellationRequested)
        {
            context.Fail("Request cancelled.");
        }
        catch (RpcException error)
        {
            logger.LogWarning("Identity session verification failed with status {Status}.", error.StatusCode);
            context.HttpContext.Items[SessionCheckFailed] = true;
            context.Fail("The session could not be verified.");
        }
    }

    public override Task Challenge(JwtBearerChallengeContext context)
    {
        if (!context.HttpContext.Items.ContainsKey(SessionCheckFailed))
            return Task.CompletedTask;
        context.HandleResponse();
        return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "IdentityService is unavailable.").ExecuteAsync(context.HttpContext);
    }
}
