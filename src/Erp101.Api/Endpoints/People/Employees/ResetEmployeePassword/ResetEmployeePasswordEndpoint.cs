using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Employees.Commands.ResetEmployeePassword;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Employees.ResetEmployeePassword;

internal sealed class ResetEmployeePasswordEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("employees/{id:guid}/reset-password", async (Guid id, ResetEmployeePasswordRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new ResetEmployeePasswordCommand(id, r.NewPassword), ct)).ToETagResult(response, e => e.Version))
            .RequireAuthorization(Permissions.AdminUsers)
            .WithTags(PeopleTags.Employees)
            .WithSummary("تعيين كلمة سر جديدة من المدير")
            .WithDescription("بتنقطع جلسات الموظف، وبيصير مجبور يغيّرها بأول دخول.");
}
