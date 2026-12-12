using Erp101.Api.Infrastructure;
using Erp101.Application.Features.System.Backups.Commands.CreateBackup;
using Mediator;

namespace Erp101.Api.Endpoints.System.Backups.CreateBackup;

internal sealed class CreateBackupEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("system/backups", async (ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(new CreateBackupCommand(), ct);
                return result.IsSuccess ? Results.Accepted($"/api/v1/system/backups/{result.Value.Id}", result.Value) : result.Error.ToProblem();
            })
            .WithTags(SystemTags.Backups)
            .WithSummary("إنشاء نسخة احتياطية (قاعدة البيانات والملفات)")
            .WithDescription("202 with the manifest (status running); the work continues in the background. Poll GET system/backups/{id} until status is ready or failed (the reason is in error). "
                + "409 Backup.Busy while another backup or restore runs; 507 Backup.DiskFull when the free disk space is below the database + files + 10 %; 503 Backup.ToolsUnavailable when pg_dump is missing. "
                + "Administrator role only (403 Backup.AdministratorOnly).");
}
