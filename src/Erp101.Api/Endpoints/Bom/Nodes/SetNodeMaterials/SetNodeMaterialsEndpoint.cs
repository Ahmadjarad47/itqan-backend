using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Nodes.Commands.SetNodeMaterials;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Nodes.SetNodeMaterials;

internal sealed class SetNodeMaterialsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("nodes/{id:guid}/materials", async (Guid id, SetNodeMaterialsRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new SetNodeMaterialsCommand(id, r.Materials ?? [], version), ct)).ToETagResult(http.Response, n => n.Version);
            })
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Nodes)
            .WithSummary("مواد المكوّن الخام (If-Match تبع المكوّن)")
            .WithDescription("materials: [{ materialId, quantity لكل وحدة من المكوّن }]. بتنبدّل القائمة كلها، وكل مادة مرة وحدة.");
}
