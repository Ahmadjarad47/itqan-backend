using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.CreatePurchase;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.CreatePurchase;

internal sealed class CreatePurchaseEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("purchases", async (CreatePurchaseRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var command = new CreatePurchaseCommand(r.Title ?? string.Empty, r.Quantity, r.Unit, r.Priority, r.MaterialId, r.WarehouseId, r.NodeId, r.Note);
                return (await sender.Send(command, ct)).ToCreatedETagResult(response, p => p.Version, p => $"/api/v1/purchases/{p.Id}");
            })
            .RequireAuthorization($"{Permissions.ProcurementManage}|{Permissions.InventoryManage}")
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Create a purchase request")
            .WithDescription("Standalone: title, quantity, unit, priority. Supply (refill a warehouse card): also materialId, and warehouseId for the receipt. "
                + "Number PR-<year>-NNN comes from the server. A component request also opens by itself when the component is decided buy "
                + "(PUT /nodes/{id}/decision); to open it by hand send nodeId (title, quantity and unit then come from the tree; 422 Purchase.ComponentNotBuy, "
                + "409 Purchase.ComponentHasRequest). note is kept on the technical-info stage. Needs procurement.manage or inventory.manage.");
}
