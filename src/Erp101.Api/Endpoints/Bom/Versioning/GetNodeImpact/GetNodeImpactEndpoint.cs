using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Queries.GetNodeImpact;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.GetNodeImpact;

internal sealed class GetNodeImpactEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("impacts/{id:guid}/compatibility", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetNodeImpactQuery(id), ct)).ToETagResult(response, i => i.Version))
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(BomTags.Versioning)
            .WithSummary("علاقة تأثير مع مصفوفة المواءمة (بترجع ETag)")
            .WithDescription("pairs = الأزواج المتوافقة. أي زوج مو مذكور = غير متوافق.");
}
