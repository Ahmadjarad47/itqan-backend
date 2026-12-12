using Erp101.Api.Infrastructure;
using Erp101.Application.Features.System.Backups.Commands.DownloadBackup;
using Mediator;

namespace Erp101.Api.Endpoints.System.Backups.DownloadBackup;

internal sealed class DownloadBackupEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("system/backups/download", async (string? token, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var result = await sender.Send(new DownloadBackupCommand(token ?? string.Empty), ct);
                if (result.IsFailure)
                {
                    return result.Error.ToProblem();
                }

                response.Headers["X-Content-Type-Options"] = "nosniff";
                response.Headers.CacheControl = "no-store";
                return Results.File(result.Value.Content, "application/x-tar", result.Value.FileName, enableRangeProcessing: true);
            })
            .AllowAnonymous()
            .WithTags(SystemTags.Backups)
            .WithSummary("تنزيل أرشيف نسخة احتياطية بالرابط")
            .WithDescription("No sign-in header: the token from POST system/backups/{id}/download-link is the proof, and it works once, within 60 seconds. "
                + "The .tar as an attachment, streamed. 404 Backup.LinkInvalid for an unknown, spent or expired token.");
}
