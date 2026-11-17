using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Nodes.Commands.DeleteBomNode;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Nodes.DeleteBomNode;

internal sealed class DeleteBomNodeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("nodes/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteBomNodeCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Nodes)
            .WithSummary("حذف مكوّن مع كل الشجرة تحته (If-Match)")
            .WithDescription("الجذر ما بينحذف لحاله (422). الرد: parentId وdeletedCount (المكوّن مع أحفاده).");
}
