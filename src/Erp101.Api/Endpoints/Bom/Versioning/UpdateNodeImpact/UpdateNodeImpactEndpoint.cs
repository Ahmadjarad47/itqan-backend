using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Commands.UpdateNodeImpact;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.UpdateNodeImpact;

internal sealed class UpdateNodeImpactEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("impacts/{id:guid}", async (Guid id, UpdateNodeImpactRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateNodeImpactCommand(id, r.Description ?? string.Empty, version), ct))
                    .ToETagResult(http.Response, i => i.Version);
            })
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Versioning)
            .WithSummary("تعديل وصف علاقة التأثير (If-Match)")
            .WithDescription("الطرفين ما بيتغيّروا: احذف العلاقة وأنشئها من جديد.");
}
