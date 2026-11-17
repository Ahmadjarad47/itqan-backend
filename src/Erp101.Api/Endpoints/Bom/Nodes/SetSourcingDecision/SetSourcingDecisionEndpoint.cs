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

                return (await sender.Send(new SetSourcingDecisionCommand(id, r.Decision, r.PurchaseUnitPrice, version), ct))
                    .ToETagResult(http.Response, n => n.Version);
            })
            .RequireAuthorization(Permissions.BomDecide)
            .WithTags(BomTags.Nodes)
            .WithSummary("قرار التوريد وسعر وحدة الشراء (If-Match)")
            .WithDescription("decision: make | buy | null. purchaseUnitPrice ≥ 0 أو null. هلق القرار بينحفظ بس؛ طلب الشراء التلقائي بييجي مع جزء المشتريات.");
}
