using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Attachments.Queries.GetAttachmentPreview;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Attachments.GetAttachmentPreview;

internal sealed class GetAttachmentPreviewEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("files/{id:guid}/preview", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var result = await sender.Send(new GetAttachmentPreviewQuery(id), ct);
                if (result.IsFailure)
                {
                    return result.Error.ToProblem();
                }

                // V2: like the download, always an attachment and never rendered by the browser.
                response.Headers["X-Content-Type-Options"] = "nosniff";
                response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
                return Results.File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
            })
            .WithTags(FilesTags.Files)
            .WithSummary("Download the viewable copy of a file")
            .WithDescription("The DXF copy of a DWG (application/dxf, <name>.dxf, Content-Disposition: attachment, nosniff). Needs the owner's view permission. "
                + "404 File.NoPreview until the background conversion has finished (previewStatus ready) or when it failed.");
}
