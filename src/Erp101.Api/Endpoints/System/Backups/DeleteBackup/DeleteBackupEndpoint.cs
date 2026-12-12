using Erp101.Api.Infrastructure;
using Erp101.Application.Features.System.Backups.Commands.DeleteBackup;
using Mediator;

namespace Erp101.Api.Endpoints.System.Backups.DeleteBackup;

internal sealed class DeleteBackupEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("system/backups/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new DeleteBackupCommand(id), ct)).ToHttpResult())
            .WithTags(SystemTags.Backups)
            .WithSummary("حذف نسخة احتياطية")
            .WithDescription("204; both files are removed. 409 Backup.Running for a backup still being made (or one a restore is using), 404 Backup.NotFound. "
                + "Administrator role only (403 Backup.AdministratorOnly). Backups are never deleted automatically.");
}
