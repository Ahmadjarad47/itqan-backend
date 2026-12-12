using Erp101.Api.Infrastructure;
using Erp101.Application.Features.System.Backups.Commands.CreateDownloadLink;
using Mediator;

namespace Erp101.Api.Endpoints.System.Backups.CreateDownloadLink;

internal sealed class CreateDownloadLinkEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("system/backups/{id:guid}/download-link", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new CreateDownloadLinkCommand(id), ct)).ToHttpResult())
            .WithTags(SystemTags.Backups)
            .WithSummary("رابط تنزيل لمرة واحدة")
            .WithDescription("{ url, expiresAt }: url is a path on this server (GET system/backups/download?token=…), valid for one download within 60 seconds. "
                + "409 Backup.NotReady unless the backup is ready. Administrator role only (403 Backup.AdministratorOnly).");
}
