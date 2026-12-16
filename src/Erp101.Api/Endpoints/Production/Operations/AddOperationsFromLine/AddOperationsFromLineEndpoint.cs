using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Operations.Commands.AddOperationsFromLine;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Operations.AddOperationsFromLine;

internal sealed class AddOperationsFromLineEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("nodes/{nodeId:guid}/operations/from-line", async (Guid nodeId, AddOperationsFromLineRequest r, ISender sender, CancellationToken ct) =>
                (await sender.Send(new AddOperationsFromLineCommand(nodeId, r.LineId, r.Stations ?? []), ct))
                    .ToCreatedResult(_ => $"/api/v1/nodes/{nodeId}/operations"))
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Operations)
            .WithSummary("إضافة عمليات لمسار مكوّن من خط إنتاج")
            .WithDescription("part 21. stations بالترتيب المطلوب: [{ workstationId, operationIds: [] }]. لكل محطة بتنضاف العمليات المعلّمة بترتيب المحطة، "
                + "ومحطة بلا عمليات معلّمة بتنضاف كعملية وحدة باسمها. المحطة الملغاة ما بتنبعت. العمليات داخل المصنع على المحطة بسعرها اليوم. خط من نوع external (مقاول خارجي) بينتج عمليات location=external وsubcontractor=اسم الخط وسعر ماكينة 0، "
                + "تسلسل آخر + 10 وتواريخ متتالية. 201 بالعمليات المضافة.");
}
