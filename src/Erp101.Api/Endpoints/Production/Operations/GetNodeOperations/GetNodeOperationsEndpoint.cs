using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Operations.Queries.GetNodeOperations;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Operations.GetNodeOperations;

internal sealed class GetNodeOperationsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("nodes/{nodeId:guid}/operations", async (Guid nodeId, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetNodeOperationsQuery(nodeId), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProductionView)
            .WithTags(ProductionTags.Operations)
            .WithSummary("مسار تصنيع مكوّن")
            .WithDescription("العمليات مرتّبة بالتسلسل، مع حجم الدفعة (كمية إنتاج المشروع × كمية المكوّن لكل منتج نهائي) ومجموع الساعات والتقدّم والحالة.");
}
