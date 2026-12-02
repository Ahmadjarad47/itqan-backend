using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Commands.SetImpactCompatibility;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.SetImpactCompatibility;

internal sealed class SetImpactCompatibilityEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("impacts/{id:guid}/compatibility", async (Guid id, SetImpactCompatibilityRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new SetImpactCompatibilityCommand(id, r.Pairs ?? [], version), ct)).ToETagResult(http.Response, i => i.Version);
            })
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Versioning)
            .WithSummary("حفظ مصفوفة المواءمة كاملة (If-Match)")
            .WithDescription("بتستبدل كل الأزواج. كل زوج لازم يكون إصدار فعّال من كل طرف (422 Compatibility.NotLinked). "
                + "إذا الطرفين متغيرين لازم كل إصدار فعّال يتوافق مع واحد عالأقل (422 Compatibility.Incomplete).");
}
