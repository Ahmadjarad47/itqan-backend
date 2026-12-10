using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Attachments.Queries.GetOfficeContent;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Attachments.GetOfficeContent;

internal sealed class GetOfficeContentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("files/{id:guid}/office/content", async (Guid id, [Microsoft.AspNetCore.Mvc.FromQuery(Name = "t")] string? token, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var result = await sender.Send(new GetOfficeContentQuery(id, token), ct);
                if (result.IsFailure)
                {
                    return result.Error.ToProblem();
                }

                response.Headers["X-Content-Type-Options"] = "nosniff";
                response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
                return Results.File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
            })
            .AllowAnonymous() // the document server has no employee token: the link token (bound to this file, 10 hours) is the authorisation
            .WithTags(FilesTags.Files)
            .WithSummary("The file's bytes for the document server (link token)")
            .WithDescription("Called by OnlyOffice with the t token from the editor config, not by the browser. 401 File.OfficeTokenInvalid for a missing, wrong, other-file or expired token.");
}
