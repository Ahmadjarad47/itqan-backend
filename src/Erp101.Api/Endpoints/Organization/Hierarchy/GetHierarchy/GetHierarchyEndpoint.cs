using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Hierarchy.Queries.GetHierarchy;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Hierarchy.GetHierarchy;

internal sealed class GetHierarchyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("hierarchy", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetHierarchyQuery(), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(OrganizationTags.Hierarchy)
            .WithSummary("الهيكل كامل: الشركة ← البرامج ← المشاريع ← الموديلات")
            .WithDescription("مع عدد الوحدات بكل حالة لكل موديل، والمشاريع اللي بدون برنامج بـ unassignedProjects.");
}
