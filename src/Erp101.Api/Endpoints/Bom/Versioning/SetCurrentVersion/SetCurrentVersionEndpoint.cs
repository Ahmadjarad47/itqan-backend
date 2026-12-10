using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Commands.SetCurrentVersion;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.SetCurrentVersion;

internal sealed class SetCurrentVersionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("nodes/{id:guid}/current-version", async (Guid id, SetCurrentVersionRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new SetCurrentVersionCommand(id, r.VersionId, version), ct)).ToETagResult(http.Response, n => n.Version);
            })
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Versioning)
            .WithSummary("الإصدار الحالي للمكوّن المتغير (If-Match)")
            .WithDescription("versionId لازم يكون إصداراً فعّالاً من إصدارات هذا المكوّن (وإلا 400 NodeVersion.NotCurrentCandidate). "
                + "المكوّن الثابت: BomNode.NotVariable. الرد هو المكوّن مع currentVersionId وcurrentVersionCode وactiveVersionCount. "
                + "بيُدقَّق ويُبث مباشرة، وبيغيّر ETag المكوّن.");
}
