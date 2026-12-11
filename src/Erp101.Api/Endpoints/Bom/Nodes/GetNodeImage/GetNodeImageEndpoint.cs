using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Nodes.Queries.GetNodeImage;
using Erp101.Domain.People;
using Mediator;
using Microsoft.Net.Http.Headers;

namespace Erp101.Api.Endpoints.Bom.Nodes.GetNodeImage;

internal sealed class GetNodeImageEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("nodes/{id:guid}/image", async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                var cached = http.Request.GetTypedHeaders().IfNoneMatch
                    .Select(tag => Guid.TryParse(tag.Tag.Value?.Trim('"'), out var imageId) ? imageId : (Guid?)null)
                    .OfType<Guid>()
                    .ToList();
                var result = await sender.Send(new GetNodeImageQuery(id, cached), ct);
                if (result.IsFailure)
                {
                    return result.Error.ToProblem();
                }

                // I8: the id is the validator, so a client may keep the picture for a day without asking again.
                var response = http.Response;
                response.Headers.ETag = $"\"{result.Value.ImageId}\"";
                response.Headers.CacheControl = "private, max-age=86400";
                response.Headers["X-Content-Type-Options"] = "nosniff";
                response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
                return result.Value.Content is { } content
                    ? Results.File(content, result.Value.ContentType)
                    : Results.StatusCode(StatusCodes.Status304NotModified);
            })
            .RequireAuthorization($"{Permissions.ProjectsView}|{Permissions.ProductionView}") // production reads the product it routes
            .WithTags(BomTags.Nodes)
            .WithSummary("The component's picture (ETag = the picture id, 304 on If-None-Match)")
            .WithDescription("The bytes with the stored content type, shown inline. Cache-Control: private, max-age=86400; X-Content-Type-Options: nosniff. "
                + "A new picture has a new id, so a changed picture is never served from an old cache entry. 404 BomNode.ImageNotFound when there is none.");
}
