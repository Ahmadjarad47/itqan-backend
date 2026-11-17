using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Nodes.Commands.UpdateBomNode;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Nodes.UpdateBomNode;

internal sealed class UpdateBomNodeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("nodes/{id:guid}", async (Guid id, UpdateBomNodeRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(
                        new UpdateBomNodeCommand(id, r.Code, r.Name, r.Description ?? string.Empty, r.Discipline, r.OwnerId, r.Quantity, r.Unit, version), ct))
                    .ToETagResult(http.Response, n => n.Version);
            })
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Nodes)
            .WithSummary("تعديل بيانات مكوّن (If-Match)")
            .WithDescription("الرمز والاسم والوصف والتخصص والمسؤول والكمية والوحدة. الأب ما بيتغيّر، والقرار إله رابط لحاله.");
}
