using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.GetMaterialById;

internal sealed class GetMaterialByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("materials/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetMaterialByIdQuery(id), ct)).ToETagResult(response, m => m.Version))
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Materials)
            .WithSummary("بطاقة منتج (يرجع ETag)")
            .WithDescription("مع أماكنها وأرصدتها، وتكلفة الوحدة، وسعر البيع (التكلفة + الهامش)، والقيمة، والمستوى.");
}
