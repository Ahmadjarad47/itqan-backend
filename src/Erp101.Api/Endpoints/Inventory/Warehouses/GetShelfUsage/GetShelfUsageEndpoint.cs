using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Warehouses.Queries.GetShelfUsage;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Warehouses.GetShelfUsage;

internal sealed class GetShelfUsageEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("warehouses/{id:guid}/shelves/usage", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetShelfUsageQuery(id), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Warehouses)
            .WithSummary("عدد البطاقات والكمية على كل رف في مستودع");
}
