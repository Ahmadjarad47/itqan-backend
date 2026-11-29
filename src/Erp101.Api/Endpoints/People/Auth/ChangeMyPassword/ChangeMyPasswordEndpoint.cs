using Erp101.Infrastructure.Authentication;
using Erp101.Api.Endpoints.People.Auth.Common;
using Erp101.Application.Features.People.Auth.Commands.ChangeMyPassword;
using Mediator;

namespace Erp101.Api.Endpoints.People.Auth.ChangeMyPassword;

internal sealed class ChangeMyPasswordEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("me/password", async (ChangeMyPasswordRequest request, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new ChangeMyPasswordCommand(request.CurrentPassword, request.NewPassword), ct)).ToSessionResult(response))
            .WithMetadata(new AllowWhilePasswordChangeRequired())
            .WithTags(PeopleTags.Auth)
            .WithSummary("تغيير كلمة السر")
            .WithDescription("ينهي باقي الجلسات ويرجع توكنات جديدة للجلسة الحالية.");
}
