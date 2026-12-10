using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Folders.Queries.GetFolderSummary;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Folders.GetFolderSummary;

internal sealed class GetFolderSummaryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("folders/summary", async (ISender sender, CancellationToken ct, string? ownerIds = null) =>
            {
                var ids = new List<Guid>();
                foreach (var part in (ownerIds ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (!Guid.TryParse(part, out var id))
                    {
                        return Results.BadRequest(new { detail = "ownerIds must be comma-separated ids." });
                    }

                    ids.Add(id);
                }

                return (await sender.Send(new GetFolderSummaryQuery(ids), ct)).ToHttpResult();
            })
            .WithTags(FilesTags.Folders)
            .WithSummary("Top-level folder and file counts per component")
            .WithDescription("ownerIds=a,b,c (components, at most 200; more is 400). Answers [{ ownerId, folderCount, fileCount }]: the component's own top-level folders and top-level files, pictures not counted. Ids the caller may not see or that do not exist are left out; a caller with no view permission at all gets 403. Needs projects.view (or procurement.view for components being bought).");
}
