using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialLedger;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.GetMaterialLedger;

internal sealed class GetMaterialLedgerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("materials/{id:guid}/ledger", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetMaterialLedgerQuery(id), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .RequireRateLimiting(RateLimits.Heavy)
            .WithTags(InventoryTags.Materials)
            .WithSummary("دفتر الصنف")
            .WithDescription("الحركات من الأقدم مع الرصيد والتكلفة والقيمة بعد كل حركة، والدفعات الباقية مع تواريخ صلاحيتها.");
}
