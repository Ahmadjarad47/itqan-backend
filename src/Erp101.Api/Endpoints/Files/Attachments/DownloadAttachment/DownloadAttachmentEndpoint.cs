using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Attachments.Queries.DownloadAttachment;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Attachments.DownloadAttachment;

internal sealed class DownloadAttachmentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("files/{id:guid}/content", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var result = await sender.Send(new DownloadAttachmentQuery(id), ct);
                if (result.IsFailure)
                {
                    return result.Error.ToProblem();
                }

                // A5: always a download, never rendered by the browser.
                response.Headers["X-Content-Type-Options"] = "nosniff";
                response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
                return Results.File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
            })
            .WithTags(FilesTags.Files)
            .WithSummary("Download a file")
            .WithDescription("The bytes with the original name (Content-Disposition: attachment) and X-Content-Type-Options: nosniff. "
                + "Needs the owner's view permission. 503 File.StorageUnavailable when the object store is down.");
}
