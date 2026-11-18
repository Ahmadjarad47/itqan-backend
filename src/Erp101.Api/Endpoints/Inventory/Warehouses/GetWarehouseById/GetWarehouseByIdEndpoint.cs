using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouseById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Warehouses.GetWarehouseById;

internal sealed class GetWarehouseByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("warehouses/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetWarehouseByIdQuery(id), ct)).ToETagResult(response, w => w.Version))
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Warehouses)
            .WithSummary("مستودع واحد مع رفوفه (يرجع ETag)");
}
