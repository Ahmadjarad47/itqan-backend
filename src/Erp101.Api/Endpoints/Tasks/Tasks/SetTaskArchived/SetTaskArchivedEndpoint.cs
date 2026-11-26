using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Commands.SetTaskArchived;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.SetTaskArchived;

internal sealed class SetTaskArchivedEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("tasks/{id:guid}/archived", async (Guid id, SetTaskArchivedRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new SetTaskArchivedCommand(id, r.Archived, version), ct)).ToETagResult(http.Response, t => t.Version);
            })
            .RequireAuthorization(Permissions.TasksManage)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Archive or restore a task (If-Match)");
}
