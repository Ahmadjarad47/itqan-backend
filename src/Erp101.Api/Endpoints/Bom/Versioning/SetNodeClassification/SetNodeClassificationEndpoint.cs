using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Commands.SetNodeClassification;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.SetNodeClassification;

internal sealed class SetNodeClassificationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("nodes/{id:guid}/classification", async (Guid id, SetNodeClassificationRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(
                        new SetNodeClassificationCommand(id, r.Variability, r.Criteria ?? [], r.Note ?? string.Empty, r.InfluenceRole, r.Compatibility, version), ct))
                    .ToETagResult(http.Response, n => n.Version);
            })
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Versioning)
            .WithSummary("تصنيف المكوّن: ثابت أو متغير، ودوره (If-Match)")
            .WithDescription("variability: fixed | variable | null. criteria: market-availability | development | manufacturability | supply | other. "
                + "influenceRole: influencer | affected | both | null (both = مؤثر ومتأثر بنفس الوقت). "
                + "تغيير الدور لدور ما بيناسب علاقة موجودة للمكوّن (مثلاً both ← affected وهو مؤثر بعلاقة): 409 BomNode.HasImpacts. "
                + "المكوّن اللي بيصير متغير بيطلع له الإصدار v1 تلقائياً، وإذا هو مرتبط بمكوّنات متغيرة لازم compatibility "
                + "= [{ nodeId, versionIds[] }] بتبيّن v1 بيتوافق مع أي من إصداراتها (وإلا 422 Compatibility.Incomplete). "
                + "الرجوع لثابت مع أكتر من إصدار فعّال أو إصدار مستعمل: 409.");
}
