using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Commands.CreateNodeImpact;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.CreateNodeImpact;

internal sealed class CreateNodeImpactEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("projects/{id:guid}/impacts", async (Guid id, CreateNodeImpactRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateNodeImpactCommand(id, r.InfluencerNodeId, r.AffectedNodeId, r.Description ?? string.Empty, r.Pairs), ct))
                .ToCreatedETagResult(response, i => i.Version, i => $"/api/v1/impacts/{i.Id}/compatibility"))
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Versioning)
            .WithSummary("علاقة تأثير: مؤثر ← متأثر")
            .WithDescription("المؤثر لازم دوره influencer أو both والمتأثر affected أو both وبنفس المشروع (422 NodeImpact.InvalidRoles)، والوصف إجباري. "
                + "العلاقة اللي بتعمل حلقة (المتأثر بيأثر مباشرة أو عبر سلسلة على المؤثر): 422 NodeImpact.Cycle. "
                + "إذا الاتنين متغيرين لازم pairs = [{ influencerVersionId, affectedVersionId }] بتغطي كل إصدار فعّال بالطرفين "
                + "(422 Compatibility.Incomplete بأسماء الناقص).");
}
