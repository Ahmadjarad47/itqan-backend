using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Stock.Commands.RecordIssue;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Stock.RecordIssue;

internal sealed class RecordIssueEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("stock/issues", async (RecordIssueRequest r, ISender sender, CancellationToken ct) =>
            {
                var command = new RecordIssueCommand(
                    r.MaterialId, r.Type, r.WarehouseId, r.ShelfId, r.Quantity, r.Date, r.Reference, r.DocumentNo ?? string.Empty, r.SellPrice,
                    r.ProductionOrderId);
                return (await sender.Send(command, ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Stock)
            .WithSummary("صرف أو إتلاف")
            .WithDescription("type: issue | writeoff. بدون warehouseId: من الأماكن الأكتر رصيداً أول، حركة لكل مكان. "
                + "ما بيتجاوز الرصيد (422 Stock.Insufficient). التكلفة FIFO أو المتوسط حسب البطاقة، وبتنحفظ بالحركة.");
}
