using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Attachments.Queries.GetAttachmentById;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Attachments.GetAttachmentById;

internal sealed class GetAttachmentByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("files/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetAttachmentByIdQuery(id), ct)).ToETagResult(response, a => a.Version))
            .WithTags(FilesTags.Files)
            .WithSummary("One file's metadata (returns an ETag)");
}
