using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Employees.Commands.CreateEmployee;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Employees.CreateEmployee;

internal sealed class CreateEmployeeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("employees", async (CreateEmployeeRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateEmployeeCommand(r.Name, r.Title, r.Email, r.DepartmentId, r.RoleId, r.Password), ct))
                    .ToCreatedETagResult(response, e => e.Version, e => $"/api/v1/employees/{e.Id}"))
            .RequireAuthorization(Permissions.AdminUsers)
            .WithTags(PeopleTags.Employees)
            .WithSummary("إضافة موظف بكلمة سر أولى")
            .WithDescription("الموظف مجبور يغيّر كلمة السر بأول دخول (mustChangePassword).");
}
