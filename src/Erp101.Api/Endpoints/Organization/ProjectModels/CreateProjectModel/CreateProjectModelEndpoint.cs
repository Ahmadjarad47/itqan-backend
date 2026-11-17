using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.ProjectModels.Commands.CreateProjectModel;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.ProjectModels.CreateProjectModel;

internal sealed class CreateProjectModelEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("projects/{projectId:guid}/models", async (
                    Guid projectId, CreateProjectModelRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateProjectModelCommand(projectId, r.Code, r.Name, r.Description), ct))
                    .ToCreatedETagResult(response, m => m.Version, m => $"/api/v1/models/{m.Id}"))
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Models)
            .WithSummary("إضافة موديل لمشروع")
            .WithDescription("إذا ما انبعت code، الخادم بيقترح <رمز المشروع>.<n>.");
}
