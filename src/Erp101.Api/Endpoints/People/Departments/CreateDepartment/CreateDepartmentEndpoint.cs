using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Departments.Commands.CreateDepartment;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Departments.CreateDepartment;

internal sealed class CreateDepartmentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("departments", async (CreateDepartmentRequest request, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateDepartmentCommand(request.Name, request.Icon), ct))
                    .ToCreatedETagResult(response, d => d.Version, d => $"/api/v1/departments/{d.Id}"))
            .RequireAuthorization(Permissions.AdminUsers)
            .WithTags(PeopleTags.Departments)
            .WithSummary("إضافة قسم");
}
