using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Nodes.Commands.SetSourcingDecision;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Nodes.SetSourcingDecision;

internal sealed class SetSourcingDecisionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("nodes/{id:guid}/decision", async (Guid id, SetSourcingDecisionRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new SetSourcingDecisionCommand(id, r.Decision, version), ct))
                    .ToETagResult(http.Response, n => n.Version);
            })
            .RequireAuthorization(Permissions.BomDecide)
            .WithTags(BomTags.Nodes)
            .WithSummary("قرار التوريد (If-Match)")
            .WithDescription("decision: make | buy | assemble | null. make و assemble بيروحوا لحوض الإنتاج (مسار عمليات). سعر مكوّن الشراء من المواد المعيّنة له من المستودع (ما في سعر يدوي). بنفس الحفظ: buy بيفتح طلب شراء للمكوّن (بالكمية = كمية الإنتاج × كمية المكوّن "
                + "للمنتج النهائي) إذا ما عنده، و make أو assemble أو null بيحذفه إذا ما بدأت أي مرحلة (وإلا بيضل). رقم الطلب بيرجع بـ purchaseId.");
}
