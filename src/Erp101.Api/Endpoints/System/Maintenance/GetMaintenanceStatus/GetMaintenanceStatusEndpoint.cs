using Erp101.Api.Infrastructure;
using Erp101.Application.Features.System.Maintenance.Queries.GetMaintenanceStatus;
using Mediator;

namespace Erp101.Api.Endpoints.System.Maintenance.GetMaintenanceStatus;

internal sealed class GetMaintenanceStatusEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("system/maintenance", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetMaintenanceStatusQuery(), ct)).ToHttpResult())
            .AllowAnonymous()
            .WithTags(SystemTags.Maintenance)
            .WithSummary("هل النظام قيد الصيانة (استعادة نسخة احتياطية)؟")
            .WithDescription("Anonymous, answered even during a restore. { active, operation (restore | null), startedAt, outcome: { status (succeeded | failed), finishedAt, backupId, backupName, safetyBackupId, message } | null }. "
                + "outcome is how the last restore ended (kept for a day).");
}
