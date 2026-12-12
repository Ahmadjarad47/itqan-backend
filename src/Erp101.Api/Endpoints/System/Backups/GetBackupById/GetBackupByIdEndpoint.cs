using Erp101.Api.Infrastructure;
using Erp101.Application.Features.System.Backups.Queries.GetBackupById;
using Mediator;

namespace Erp101.Api.Endpoints.System.Backups.GetBackupById;

internal sealed class GetBackupByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("system/backups/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetBackupByIdQuery(id), ct)).ToHttpResult())
            .WithTags(SystemTags.Backups)
            .WithSummary("نسخة احتياطية واحدة (للمتابعة أثناء الإنشاء)")
            .WithDescription("The manifest. 404 Backup.NotFound. Administrator role only (403 Backup.AdministratorOnly).");
}
