using Erp101.Api.Infrastructure;
using Erp101.Application.Features.System.Backups.Queries.GetBackups;
using Mediator;

namespace Erp101.Api.Endpoints.System.Backups.GetBackups;

internal sealed class GetBackupsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("system/backups", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetBackupsQuery(), ct)).ToHttpResult())
            .WithTags(SystemTags.Backups)
            .WithSummary("قائمة النسخ الاحتياطية")
            .WithDescription("{ items: [manifest…] newest first, freeBytes, busy: { operation (backup | restore), backupId, startedAt } | null }. "
                + "manifest = { id, name, kind (manual | before-restore), status (running | ready | failed), createdAt, finishedAt, createdBy { id, name }, databaseBytes, fileCount, fileBytes, totalBytes, lastMigration, appVersion, error }. "
                + "For the administrator role only (403 Backup.AdministratorOnly), even a role holding every permission.");
}
