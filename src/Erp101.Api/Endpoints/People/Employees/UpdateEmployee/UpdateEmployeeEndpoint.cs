using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Employees.Commands.UpdateEmployee;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Employees.UpdateEmployee;

internal sealed class UpdateEmployeeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("employees/{id:guid}", async (Guid id, UpdateEmployeeRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateEmployeeCommand(id, r.Name, r.Title, r.Email, r.DepartmentId, r.RoleId, version), ct))
                    .ToETagResult(http.Response, e => e.Version);
            })
            .RequireAuthorization(Permissions.AdminUsers)
            .WithTags(PeopleTags.Employees)
            .WithSummary("تعديل موظف (If-Match)");
}
