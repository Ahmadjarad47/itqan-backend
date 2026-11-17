using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Operations.Queries.GetOperationById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Operations.GetOperationById;

internal sealed class GetOperationByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("operations/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetOperationByIdQuery(id), ct)).ToETagResult(response, o => o.Version))
            .RequireAuthorization(Permissions.ProductionView)
            .WithTags(ProductionTags.Operations)
            .WithSummary("عملية واحدة (يرجع ETag)");
}
