using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Folders.Queries.GetFolders;
using Erp101.Domain.Files;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Folders.GetFolders;

internal sealed class GetFoldersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("folders", async (ISender sender, CancellationToken ct, string? ownerType = null, Guid? ownerId = null) =>
            {
                if (KebabCaseEnum.ParseQuery<AttachmentOwnerType>(ownerType, nameof(ownerType), out var ownerProblem) is not { } owner || ownerId is not { } id)
                {
                    return ownerProblem ?? Results.BadRequest(new { detail = "ownerType and ownerId are required." });
                }

                return (await sender.Send(new GetFoldersQuery(owner, id), ct)).ToHttpResult();
            })
            .WithTags(FilesTags.Folders)
            .WithSummary("The folders of a component")
            .WithDescription("ownerType=bom-node and ownerId are required. A flat list ordered by name: { id, parentId, name, folderCount, fileCount, version }; the counts are direct children only. Needs projects.view (or procurement.view for a component being bought).");
}
