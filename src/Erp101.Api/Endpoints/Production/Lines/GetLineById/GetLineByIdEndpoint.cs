using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Lines.Queries.GetLineById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Lines.GetLineById;

internal sealed class GetLineByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("production/lines/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetLineByIdQuery(id), ct)).ToETagResult(response, l => l.Version))
            .RequireAuthorization(Permissions.ProductionView)
            .WithTags(ProductionTags.Lines)
            .WithSummary("خط إنتاج (ETag)");
}
