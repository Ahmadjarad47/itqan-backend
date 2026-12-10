using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Folders.Commands.MoveFolder;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Folders.MoveFolder;

internal sealed class MoveFolderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("folders/{id:guid}/move", async (Guid id, MoveFolderRequest body, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new MoveFolderCommand(id, body.ParentId, version), ct)).ToETagResult(http.Response, f => f.Version);
            })
            .WithTags(FilesTags.Folders)
            .WithSummary("Move a folder (If-Match)")
            .WithDescription("Body { parentId? }; no parentId = top level. Needs bom.edit. Only inside the same component (400 Folder.WrongOwner); never into itself or a sub-folder (409 Folder.Cycle); "
                + "409 Folder.NameTaken, 400 Folder.TooDeep, 404 Folder.NotFound.");
}
