using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Nodes.Queries.GetSuggestedChildCode;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Nodes.GetSuggestedChildCode;

internal sealed class GetSuggestedChildCodeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("nodes/{id:guid}/suggested-code", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetSuggestedChildCodeQuery(id), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Nodes)
            .WithSummary("الرمز المقترح لابن جديد")
            .WithDescription("تحت الجذر <بادئة الجذر>-<n>، وتحت غيره <رمز الأب>.<n>، وn أول رقم فاضي. مع مستوى الابن الجديد واسمه.");
}
