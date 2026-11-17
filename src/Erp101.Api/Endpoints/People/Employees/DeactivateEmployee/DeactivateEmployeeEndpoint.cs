using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Employees.Commands.DeactivateEmployee;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Employees.DeactivateEmployee;

internal sealed class DeactivateEmployeeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("employees/{id:guid}/deactivate", async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeactivateEmployeeCommand(id, version), ct)).ToETagResult(http.Response, e => e.Version);
            })
            .RequireAuthorization(Permissions.AdminUsers)
            .WithTags(PeopleTags.Employees)
            .WithSummary("تعطيل موظف (If-Match)")
            .WithDescription("ما بيقدر يسجّل دخول، وجلساته المفتوحة بتنقطع. ممنوع تعطيل نفسك أو آخر مدير نشط.");
}
