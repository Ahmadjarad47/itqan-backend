using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Employees.Commands.ActivateEmployee;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Employees.ActivateEmployee;

internal sealed class ActivateEmployeeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("employees/{id:guid}/activate", async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new ActivateEmployeeCommand(id, version), ct)).ToETagResult(http.Response, e => e.Version);
            })
            .RequireAuthorization(Permissions.AdminUsers)
            .WithTags(PeopleTags.Employees)
            .WithSummary("تفعيل موظف (If-Match)");
}
