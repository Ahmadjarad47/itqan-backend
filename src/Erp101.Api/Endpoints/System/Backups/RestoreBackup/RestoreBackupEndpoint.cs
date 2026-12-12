using Erp101.Api.Infrastructure;
using Erp101.Application.Features.System.Backups.Commands.RestoreBackup;
using Mediator;

namespace Erp101.Api.Endpoints.System.Backups.RestoreBackup;

internal sealed class RestoreBackupEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("system/backups/{id:guid}/restore", async (Guid id, RestoreBackupRequest? request, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(new RestoreBackupCommand(id, request?.ConfirmName ?? string.Empty), ct);
                return result.IsSuccess ? Results.Accepted($"/api/v1/system/backups/{result.Value.RestoreBackupId}", result.Value) : result.Error.ToProblem();
            })
            .WithTags(SystemTags.Backups)
            .WithSummary("استعادة النظام إلى نسخة احتياطية")
            .WithDescription("Body { confirmName } must equal the backup's name (400 Backup.ConfirmationMismatch). 202 { restoreBackupId }: the before-restore safety backup made first (poll GET system/backups/{id}); then the system goes into maintenance "
                + "(every request but GET system/maintenance and /health gets 503 System.Maintenance with Retry-After), the database and files are restored, every refresh token is revoked and every employee must sign in again. "
                + "The outcome is in GET system/maintenance. 409 Backup.NotReady | Backup.Busy | Backup.NewerVersion; 507 Backup.DiskFull. Administrator role only (403 Backup.AdministratorOnly).");
}
