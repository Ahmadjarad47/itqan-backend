using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Departments.Commands.DeleteDepartment;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Departments.DeleteDepartment;

internal sealed class DeleteDepartmentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("departments/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteDepartmentCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.AdminUsers)
            .WithTags(PeopleTags.Departments)
            .WithSummary("حذف قسم (If-Match)، ممنوع إذا فيه موظفين");
}
