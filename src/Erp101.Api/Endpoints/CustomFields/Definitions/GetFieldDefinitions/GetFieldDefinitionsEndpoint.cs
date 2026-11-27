using Erp101.Api.Infrastructure;
using Erp101.Application.Features.CustomFields.Definitions.Queries.GetFieldDefinitions;
using Erp101.Domain.CustomFields;
using Mediator;

namespace Erp101.Api.Endpoints.CustomFields.Definitions.GetFieldDefinitions;

internal sealed class GetFieldDefinitionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("custom-fields", async (ISender sender, CancellationToken ct, string? entity = null, bool active = false) =>
            {
                var parsed = KebabCaseEnum.ParseQuery<CustomFieldEntity>(entity, nameof(entity), out var problem);
                return problem ?? (await sender.Send(new GetFieldDefinitionsQuery(parsed, active), ct)).ToHttpResult();
            })
            .WithTags(CustomFieldsTags.Definitions)
            .WithSummary("Field definitions")
            .WithDescription("Ordered by entity then position. entity: bom-node | supplier | purchase | material | operation. active=true keeps the fields forms show. "
                + "Open to any signed-in user (forms need them).");
}
