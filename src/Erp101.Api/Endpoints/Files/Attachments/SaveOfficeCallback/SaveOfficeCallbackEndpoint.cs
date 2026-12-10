using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Attachments.Commands.SaveOfficeCallback;
using Erp101.Domain.Common;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Attachments.SaveOfficeCallback;

internal sealed class SaveOfficeCallbackEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("files/{id:guid}/office/callback",
                async (Guid id, [Microsoft.AspNetCore.Mvc.FromQuery(Name = "t")] string? token, SaveOfficeCallbackRequest? body, HttpRequest request, ISender sender, CancellationToken ct) =>
                {
                    var result = await sender.Send(new SaveOfficeCallbackCommand(id, token, body?.Token, request.Headers.Authorization.ToString()), ct);
                    return result.IsSuccess ? Results.Json(new { error = 0 })
                        : result.Error.Type is ErrorType.Unauthorized or ErrorType.NotFound ? result.Error.ToProblem()
                        : Results.Json(new { error = 1 }); // the answer the document server understands as "not saved"
                })
            .AllowAnonymous() // authorised by the link token and OnlyOffice's own signature
            .WithTags(FilesTags.Files)
            .WithSummary("The save callback of the Office editor (link token + OnlyOffice signature)")
            .WithDescription("Called by OnlyOffice. Both the t token and the OnlyOffice JWT (body token or Authorization: Bearer) must be valid, else 401. Status 2 and 6 take the edited file "
                + "from the document server's address only and replace the stored file (the version changes); other statuses answer { \"error\": 0 }. A refused or failed save answers { \"error\": 1 }.");
}
