using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Folders.Commands.DeleteFolder;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Folders.DeleteFolder;

internal sealed class DeleteFolderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("folders/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteFolderCommand(id, version), ct)).ToHttpResult();
            })
            .WithTags(FilesTags.Folders)
            .WithSummary("Delete a folder with its sub-folders and files (If-Match)")
            .WithDescription("Needs bom.edit. The folder, all its sub-folders and every file inside are removed; the stored objects go after the save commits.");
}
