using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Attachments.Commands.MoveAttachment;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Attachments.MoveAttachment;

internal sealed class MoveAttachmentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("files/{id:guid}/move", async (Guid id, MoveAttachmentRequest body, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new MoveAttachmentCommand(id, body.FolderId, version), ct)).ToETagResult(http.Response, a => a.Version);
            })
            .WithTags(FilesTags.Files)
            .WithSummary("Move a component file to another folder (If-Match)")
            .WithDescription("Body { folderId? }; no folderId = the component's top level. Needs bom.edit. Only inside the same component (400 Folder.WrongOwner), 404 Folder.NotFound, "
                + "at most 100 files per folder (409 File.TooMany).");
}
