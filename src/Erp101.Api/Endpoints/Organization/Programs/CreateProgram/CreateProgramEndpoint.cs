using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Programs.Commands.CreateProgram;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Programs.CreateProgram;

internal sealed class CreateProgramEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("programs", async (CreateProgramRequest request, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateProgramCommand(request.Code, request.Name, request.Description), ct))
                    .ToCreatedETagResult(response, p => p.Version, p => $"/api/v1/programs/{p.Id}"))
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Programs)
            .WithSummary("إنشاء برنامج");
}
