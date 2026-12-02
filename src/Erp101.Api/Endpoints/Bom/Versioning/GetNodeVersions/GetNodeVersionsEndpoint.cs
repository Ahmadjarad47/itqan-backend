using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Queries.GetNodeVersions;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.GetNodeVersions;

internal sealed class GetNodeVersionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("nodes/{id:guid}/versions", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetNodeVersionsQuery(id), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(BomTags.Versioning)
            .WithSummary("إصدارات المكوّن")
            .WithDescription("الأقدم أولاً، مع المسحوبة (retired). code = كود المكوّن + _v + الرقم. used = مستعمل بتهيئة إنتاج.");
}
