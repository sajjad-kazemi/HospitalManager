using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HospitalManager.Auditing;

[Index(nameof(OccurredAt))]
[Index(nameof(ActorId), nameof(OccurredAt))]
[Index(nameof(TraceId))]
public sealed class AuditEntry
{
    public long Id { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; } = DateTimeOffset.UtcNow;
    public Guid? ActorId { get; init; }
    [MaxLength(64)] public required string TraceId { get; init; }
    [MaxLength(128)] public required string Operation { get; init; }
    [MaxLength(32)] public required string Result { get; init; }
    public string? Targets { get; init; }

    public static string Trace() => Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
}

// Use a fresh context so a failed request cannot flush unrelated tracked changes.
public sealed class AuditWriter<TContext>(IServiceScopeFactory scopes, ILogger<AuditWriter<TContext>> logger)
    where TContext : DbContext
{
    public async Task AppendAsync(AuditEntry entry)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<TContext>();
            db.Add(entry);
            await db.SaveChangesAsync(timeout.Token);
        }
        catch (Exception error)
        {
            logger.LogCritical("Audit write failed for {Operation}, trace {TraceId}, result {Result}, error {Type}",
                entry.Operation, entry.TraceId, entry.Result, error.GetType().Name);
        }
    }
}
