using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Departments.Commands.UpdateDepartment;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Departments.UpdateDepartment;

internal sealed class UpdateDepartmentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("departments/{id:guid}", async (Guid id, UpdateDepartmentRequest request, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateDepartmentCommand(id, request.Name, request.Icon, version), ct))
                    .ToETagResult(http.Response, d => d.Version);
            })
            .RequireAuthorization(Permissions.AdminUsers)
            .WithTags(PeopleTags.Departments)
            .WithSummary("تعديل قسم (If-Match)");
}
