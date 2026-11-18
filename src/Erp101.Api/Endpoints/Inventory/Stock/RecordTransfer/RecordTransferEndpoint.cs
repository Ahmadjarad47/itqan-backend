using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Stock.Commands.RecordTransfer;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Stock.RecordTransfer;

internal sealed class RecordTransferEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("stock/transfers", async (RecordTransferRequest r, ISender sender, CancellationToken ct) =>
            {
                var command = new RecordTransferCommand(
                    r.MaterialId, r.From.WarehouseId, r.From.ShelfId, r.To.WarehouseId, r.To.ShelfId, r.Quantity, r.Date, r.Reference ?? string.Empty);
                return (await sender.Send(command, ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Stock)
            .WithSummary("مناقلة بين مكانين")
            .WithDescription("from وto: { warehouseId, shelfId? }. حركتين بنفس transferId، والتكلفة ما بتتغيّر. ما بتتجاوز رصيد المصدر.");
}
