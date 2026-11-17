using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Programs.Commands.UpdateProgram;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Programs.UpdateProgram;

internal sealed class UpdateProgramEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("programs/{id:guid}", async (Guid id, UpdateProgramRequest request, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateProgramCommand(id, request.Code, request.Name, request.Description, version), ct))
                    .ToETagResult(http.Response, p => p.Version);
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Programs)
            .WithSummary("تعديل برنامج (If-Match)");
}
