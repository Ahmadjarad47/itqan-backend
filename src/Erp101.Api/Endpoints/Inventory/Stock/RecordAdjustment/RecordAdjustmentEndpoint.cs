using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Stock.Commands.RecordAdjustment;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Stock.RecordAdjustment;

internal sealed class RecordAdjustmentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("stock/adjustments", async (RecordAdjustmentRequest r, ISender sender, CancellationToken ct) =>
            {
                var command = new RecordAdjustmentCommand(r.MaterialId, r.WarehouseId, r.ShelfId, r.CountedQuantity, r.Date, r.Reference);
                return (await sender.Send(command, ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Stock)
            .WithSummary("تسوية جرد")
            .WithDescription("الكمية المعدودة بالمكان، والخادم بيسجّل الفرق كحركة adjustment. الزيادة بتكلفة الوحدة الحالية. ما في فرق ← 422 Stock.NoDifference.");
}
