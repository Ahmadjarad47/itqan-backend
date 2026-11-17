using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Nodes.Commands.CreateBomNode;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Nodes.CreateBomNode;

internal sealed class CreateBomNodeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("nodes/{parentId:guid}/children", async (
                    Guid parentId, CreateBomNodeRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(
                        new CreateBomNodeCommand(parentId, r.Code, r.Name, r.Description ?? string.Empty, r.Discipline, r.OwnerId, r.Quantity, r.Unit), ct))
                    .ToCreatedETagResult(response, n => n.Version, n => $"/api/v1/nodes/{n.Id}"))
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Nodes)
            .WithSummary("إضافة مكوّن تحت مكوّن")
            .WithDescription("إذا ما انبعت code الخادم بيقترح واحد. quantity > 0 (لكل وحدة من الأب). "
                + "discipline: mechanical | electrical | electronic | pneumatic | hydraulic | software | other. "
                + "unit: pcs | kg | m | m2 | l | set | pack. المكوّن الجديد بدون قرار توريد.");
}
