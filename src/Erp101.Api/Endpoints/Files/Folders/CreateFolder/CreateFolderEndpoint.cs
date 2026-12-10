using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Folders.Commands.CreateFolder;
using Erp101.Domain.Files;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Folders.CreateFolder;

internal sealed class CreateFolderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("folders", async (CreateFolderRequest body, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                if (KebabCaseEnum.ParseQuery<AttachmentOwnerType>(body.OwnerType, nameof(body.OwnerType), out var ownerProblem) is not { } owner)
                {
                    return ownerProblem ?? Results.BadRequest(new { detail = "ownerType is required." });
                }

                var result = await sender.Send(new CreateFolderCommand(owner, body.OwnerId, body.ParentId, body.Name ?? string.Empty), ct);
                return result.ToCreatedETagResult(response, f => f.Version, f => $"/api/v1/folders/{f.Id}");
            })
            .WithTags(FilesTags.Folders)
            .WithSummary("Create a folder")
            .WithDescription("Body { ownerType: bom-node, ownerId, parentId?, name }; no parentId = top level. Needs bom.edit. Name 1 to 120 characters without / \\ : * ? \" < > | (400 Folder.InvalidName), "
                + "unique among its siblings ignoring case (409 Folder.NameTaken), depth at most 10 (400 Folder.TooDeep), at most 300 per component (409 Folder.TooMany). Returns 201 with ETag and Location.");
}
