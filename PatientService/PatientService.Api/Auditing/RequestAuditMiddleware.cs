using HospitalManager.Auditing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Controllers;
using PatientService.Application.Admissions;
using PatientService.Application.Discharges;
using PatientService.Application.MedicalRecords;
using PatientService.Application.Navigation;
using PatientService.Application.Pagination;
using PatientService.Application.Patients;
using PatientService.Application.Transfers;
using PatientService.Infrastructure;

namespace PatientService.Api.Auditing;

public sealed class RequestAuditMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AuditWriter<PatientDbContext> writer)
    {
        var action = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
        if (action is null)
        {
            await next(context);
            return;
        }

        var targets = new List<string>();
        context.Items[typeof(AuditTargetsFilter)] = targets;
        foreach (var (key, value) in context.Request.RouteValues)
        {
            if (Guid.TryParse(value?.ToString(), out var id))
                targets.Add($"{key}={id}");
            else if (key == "role" && value is "Receptionist" or "Doctor" or "Nurse" or "Admin")
                targets.Add($"role={value}");
            else if (key == "id" && value is "menu" or "users" or "permissions" or "patients" or "departments" or "admissions" or "transfers" or "discharges")
                targets.Add($"id={value}");
        }

        var status = 500;
        try
        {
            await next(context);
            status = context.Response.StatusCode;
        }
        finally
        {
            await writer.AppendAsync(new AuditEntry
            {
                TraceId = AuditEntry.Trace(),
                ActorId = context.User.Identity?.IsAuthenticated == true &&
                    Guid.TryParse(context.User.FindFirst("sub")?.Value, out var actor) ? actor : null,
                Operation = $"{context.Request.Method} {action.ControllerName}.{action.ActionName}",
                Result = context.RequestAborted.IsCancellationRequested ? "499" : status.ToString(),
                Targets = targets.Count == 0 ? null : string.Join(",", targets.Distinct())
            });
        }
    }
}

// Only extract identifiers from known DTOs, never serialize a request or a response.
public sealed class AuditTargetsFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.HttpContext.Items[typeof(AuditTargetsFilter)] is not List<string> targets ||
            context.Result is not ObjectResult result) return;

        IEnumerable<Guid> ids = result.Value switch
        {
            IEnumerable<PatientService.Application.Clinical.PatientSummary> summaries => summaries.Select(s => s.PatientId),
            PagedResult<PatientService.Application.Clinical.TimelineEvent> events => events.Items.Select(e => e.ResourceId),
            IEnumerable<AdmissionProgress> rows => rows.Select(row => row.AdmissionId),
            PatientDetails row => [row.Id],
            AdmissionDetails row => [row.Id],
            MedicalRecordDetails row => [row.Id],
            TransferDetails row => [row.Id],
            DischargeDetails row => [row.Id],
            PagedResult<PatientDetails> page => page.Items.Select(row => row.Id),
            PagedResult<AdmissionDetails> page => page.Items.Select(row => row.Id),
            PagedResult<TransferDetails> page => page.Items.Select(row => row.Id),
            PagedResult<DischargeDetails> page => page.Items.Select(row => row.Id),
            IEnumerable<MedicalRecordDetails> records => records.Select(row => row.Id),
            _ => []
        };
        targets.AddRange(ids.Select(id => $"id={id}"));
        if (result.Value is MenuItemDetails item) targets.Add($"menu={item.Id}");
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
