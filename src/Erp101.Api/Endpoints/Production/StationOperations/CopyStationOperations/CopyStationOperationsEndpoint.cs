using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.StationOperations.Commands.CopyStationOperations;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.StationOperations.CopyStationOperations;

internal sealed class CopyStationOperationsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("station-operations/copy", async (CopyStationOperationsRequest r, ISender sender, CancellationToken ct) =>
                (await sender.Send(new CopyStationOperationsCommand(r.WorkstationId, r.OperationIds ?? []), ct))
                    .ToCreatedResult(_ => $"/api/v1/station-operations?workstationId={r.WorkstationId}"))
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.StationOperations)
            .WithSummary("نسخ عمليات من محطة لمحطة")
            .WithDescription("operationIds من أي محطة بتنسخ (الاسم والدقائق) لآخر قائمة workstationId، والأصل بيضل. 201 بالنسخ. عملية غير موجودة: 404 StationOperation.NotFound. الأسماء الموجودة في المحطة الهدف بتتخطّى (مش خطأ)، وممكن النتيجة تكون قائمة فاضية.");
}
