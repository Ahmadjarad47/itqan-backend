using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Attachments.Commands.DeleteAttachment;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Attachments.DeleteAttachment;

internal sealed class DeleteAttachmentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("files/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteAttachmentCommand(id, version), ct)).ToHttpResult();
            })
            .WithTags(FilesTags.Files)
            .WithSummary("Delete a file (If-Match)")
            .WithDescription("Needs the owner's edit permission; a component picture is removed with DELETE nodes/{id}/image instead (400 File.UseImageEndpoint). The row goes first, the stored object after the save commits.");
}
