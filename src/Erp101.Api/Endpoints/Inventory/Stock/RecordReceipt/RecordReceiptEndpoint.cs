using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Stock.Commands.RecordReceipt;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Stock.RecordReceipt;

internal sealed class RecordReceiptEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("stock/receipts", async (RecordReceiptRequest r, ISender sender, CancellationToken ct) =>
            {
                var command = new RecordReceiptCommand(
                    r.MaterialId, r.WarehouseId, r.ShelfId, r.Quantity, r.UnitCost, r.Date, r.Source,
                    r.DocumentNo ?? string.Empty, r.Reference ?? string.Empty, r.ExpiryDate);
                return (await sender.Send(command, ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Stock)
            .WithSummary("تسجيل وارد")
            .WithDescription("source: invoice | opening | return | other. الرد: الحركة، ورصيد البطاقة وتكلفة وحدتها بعدها.");
}
