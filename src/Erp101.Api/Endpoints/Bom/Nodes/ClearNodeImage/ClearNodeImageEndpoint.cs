using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Nodes.Commands.ClearNodeImage;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Nodes.ClearNodeImage;

internal sealed class ClearNodeImageEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("nodes/{id:guid}/image", async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new ClearNodeImageCommand(id, version), ct)).ToETagResult(http.Response, n => n.Version);
            })
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Nodes)
            .WithSummary("Remove the component's picture (If-Match)")
            .WithDescription("If-Match is the component's version. Removes the picture row and, after the save commits, its stored object. "
                + "Answers the component with its new ETag; 404 BomNode.ImageNotFound when it has no picture.");
}
