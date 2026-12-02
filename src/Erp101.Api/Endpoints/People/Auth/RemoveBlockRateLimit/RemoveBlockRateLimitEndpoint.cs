using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Auth.Commands.RemoveBlockRateLimit;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Auth.RemoveBlockRateLimit;

internal sealed class RemoveBlockRateLimitEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("employees/{id:guid}/login-block", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new RemoveBlockRateLimitCommand(id), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.AdminUsers)
            .WithTags(PeopleTags.Auth)
            .WithSummary("رفع حظر الدخول عن موظف")
            .WithDescription("بعد محاولات خاطئة كثيرة يتوقف الدخول 15 دقيقة. هذا بيمسح العدّاد فيقدر الموظف يجرّب فوراً.");
}
