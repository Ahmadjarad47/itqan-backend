using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Persistence.Interceptors;

/// <summary>
/// A6: when a save deletes <see cref="Attachment"/> rows (an attachment removed, or its owner deleted), the stored objects are deleted
/// after the save has committed, so a rolled-back save never loses a file. A failed object delete is logged, never shown to the user.
/// </summary>
public sealed class AttachmentObjectsInterceptor(IFileStorage storage, ILogger<AttachmentObjectsInterceptor> logger)
    : AfterCommitInterceptor<string>
{
    protected override IEnumerable<string> Collect(DbContext context) =>
        context.ChangeTracker.Entries<Attachment>().Where(e => e.State == EntityState.Deleted).Select(e => e.Entity.StorageKey);

    protected override async Task RunAsync(DbContext context, IReadOnlyList<string> work, CancellationToken cancellationToken)
    {
        foreach (var key in work)
        {
            var deleted = await storage.DeleteAsync(key, cancellationToken);
            if (deleted.IsFailure)
            {
                logger.LogWarning("Could not delete stored object {Key}: {Error}", key, deleted.Error.Code);
            }
        }
    }
}
