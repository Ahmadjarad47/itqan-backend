using System.Text.Json;
using Erp101.Domain.Backups;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// B14: backups are files, not entities, so the audit rows are written here directly (entity <c>system.backups</c>, the manifest's id). The
/// restore entry is written after the database restore, into the restored database, so it survives it.
/// </summary>
public sealed class BackupAudit(IServiceScopeFactory scopes, TimeProvider time, ILogger<BackupAudit> logger)
{
    public const string Entity = "system.backups";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task CreatedAsync(BackupManifest manifest, CancellationToken cancellationToken) =>
        WriteAsync(manifest, AuditAction.Insert, manifest.CreatedBy.Id, new { @event = "created", name = manifest.Name, kind = manifest.Kind.ToString(), manifest.TotalBytes }, cancellationToken);

    public Task DownloadedAsync(BackupManifest manifest, BackupActor actor, CancellationToken cancellationToken) =>
        WriteAsync(manifest, AuditAction.Update, actor.Id, new { @event = "downloaded", name = manifest.Name }, cancellationToken);

    public Task DeletedAsync(BackupManifest manifest, BackupActor actor, CancellationToken cancellationToken) =>
        WriteAsync(manifest, AuditAction.Delete, actor.Id, new { @event = "deleted", name = manifest.Name }, cancellationToken);

    public Task RestoredAsync(BackupManifest manifest, BackupActor actor, string result, string? safetyBackup, string? message, CancellationToken cancellationToken) =>
        WriteAsync(manifest, AuditAction.Update, actor.Id, new { @event = "restored", name = manifest.Name, result, safetyBackup, message }, cancellationToken);

    private async Task WriteAsync(BackupManifest manifest, AuditAction action, Guid userId, object details, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var json = JsonSerializer.Serialize(details, Json);
            db.Set<AuditLogEntry>().Add(new AuditLogEntry
            {
                Entity = Entity,
                EntityId = manifest.Id,
                Action = action,
                Before = action == AuditAction.Delete ? json : null,
                After = action == AuditAction.Delete ? null : json,
                UserId = userId,
                At = time.GetUtcNow(),
            });
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The backup itself is what matters; a lost audit row is logged, never turned into a failed backup.
            logger.LogError(ex, "Could not write the audit entry of backup {Name}", manifest.Name);
        }
    }
}
