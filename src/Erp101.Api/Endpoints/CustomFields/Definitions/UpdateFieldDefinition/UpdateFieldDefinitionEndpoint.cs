using Erp101.Api.Infrastructure;
using Erp101.Application.Features.CustomFields.Definitions.Commands.UpdateFieldDefinition;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.CustomFields.Definitions.UpdateFieldDefinition;

internal sealed class UpdateFieldDefinitionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("custom-fields/{id:guid}", async (Guid id, UpdateFieldDefinitionRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new UpdateFieldDefinitionCommand(
                    id, r.Label ?? string.Empty, r.Required, r.Options ?? [], r.Placeholder ?? string.Empty, r.Unit ?? string.Empty, r.Active, r.ShowInList, version);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, d => d.Version);
            })
            .RequireAuthorization(Permissions.AdminFields)
            .WithTags(CustomFieldsTags.Definitions)
            .WithSummary("Edit a field (If-Match)")
            .WithDescription("Everything but the entity and the type. active=false hides the field from forms; its stored values are kept.");
}
