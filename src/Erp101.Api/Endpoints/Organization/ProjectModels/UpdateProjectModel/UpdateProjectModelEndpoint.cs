using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.ProjectModels.Commands.UpdateProjectModel;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.ProjectModels.UpdateProjectModel;

internal sealed class UpdateProjectModelEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("models/{id:guid}", async (Guid id, UpdateProjectModelRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateProjectModelCommand(id, r.Code, r.Name, r.Description, version), ct))
                    .ToETagResult(http.Response, m => m.Version);
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Models)
            .WithSummary("تعديل موديل (If-Match)")
            .WithDescription("الأرقام التسلسلية الموجودة ما بتتغيّر إذا تغيّر الرمز.");
}
