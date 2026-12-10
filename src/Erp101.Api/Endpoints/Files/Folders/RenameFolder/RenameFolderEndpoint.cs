using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Folders.Commands.RenameFolder;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Folders.RenameFolder;

internal sealed class RenameFolderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPatch("folders/{id:guid}", async (Guid id, RenameFolderRequest body, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new RenameFolderCommand(id, body.Name ?? string.Empty, version), ct)).ToETagResult(http.Response, f => f.Version);
            })
            .WithTags(FilesTags.Folders)
            .WithSummary("Rename a folder (If-Match)")
            .WithDescription("Body { name }. Needs bom.edit. 400 Folder.InvalidName, 409 Folder.NameTaken, 404 Folder.NotFound, 412 stale, 428 missing If-Match.");
}
