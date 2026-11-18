using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitionById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Requisitions.GetRequisitionById;

internal sealed class GetRequisitionByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("requisitions/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetRequisitionByIdQuery(id), ct)).ToETagResult(response, r => r.Version))
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Requisitions)
            .WithSummary("طلب احتياج واحد (يرجع ETag)")
            .WithDescription("مع أسطره. وهو مفتوح: لكل سطر الرصيد المتاح والمكان المقترح للصرف (المستودع المطلوب أول، بعدين الأكتر رصيداً) والكمية المقترحة.");
}
