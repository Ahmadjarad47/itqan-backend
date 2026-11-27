using Erp101.Api.Infrastructure;
using Erp101.Application.Features.CustomFields.Definitions.Commands.DeleteFieldDefinition;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.CustomFields.Definitions.DeleteFieldDefinition;

internal sealed class DeleteFieldDefinitionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("custom-fields/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteFieldDefinitionCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.AdminFields)
            .WithTags(CustomFieldsTags.Definitions)
            .WithSummary("Delete a field (If-Match)")
            .WithDescription("The values already stored in records are kept (hidden, not validated). Deactivating the field is the gentler option.");
}
