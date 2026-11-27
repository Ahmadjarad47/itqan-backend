using Erp101.Api.Infrastructure;
using Erp101.Application.Features.CustomFields.Definitions.Queries.GetFieldDefinitionById;
using Mediator;

namespace Erp101.Api.Endpoints.CustomFields.Definitions.GetFieldDefinitionById;

internal sealed class GetFieldDefinitionByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("custom-fields/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetFieldDefinitionByIdQuery(id), ct)).ToETagResult(response, d => d.Version))
            .WithTags(CustomFieldsTags.Definitions)
            .WithSummary("One field definition (returns an ETag)");
}
