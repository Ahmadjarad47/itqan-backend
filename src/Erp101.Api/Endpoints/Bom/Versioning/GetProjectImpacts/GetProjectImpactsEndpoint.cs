using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Queries.GetProjectImpacts;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.GetProjectImpacts;

internal sealed class GetProjectImpactsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("projects/{id:guid}/impacts", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetProjectImpactsQuery(id), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(BomTags.Versioning)
            .WithSummary("علاقات التأثير بالمشروع مع مصفوفة المواءمة")
            .WithDescription("كل علاقة: المؤثر والمتأثر، الوصف، وpairs = أزواج الإصدارات المتوافقة (الفعّالة).");
}
