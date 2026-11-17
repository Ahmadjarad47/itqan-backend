using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Programs.Commands.DeleteProgram;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Programs.DeleteProgram;

internal sealed class DeleteProgramEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("programs/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteProgramCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Programs)
            .WithSummary("حذف برنامج (If-Match)، ممنوع إذا تحته مشاريع");
}
