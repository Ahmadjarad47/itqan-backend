using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Commands.CreateNodeVersion;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.CreateNodeVersion;

internal sealed class CreateNodeVersionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("nodes/{id:guid}/versions", async (Guid id, CreateNodeVersionRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateNodeVersionCommand(id, r.Description ?? string.Empty, r.MaterialId, r.Compatibility), ct))
                .ToCreatedETagResult(response, v => v.Version, v => $"/api/v1/nodes/{v.NodeId}/versions"))
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Versioning)
            .WithSummary("إضافة إصدار لمكوّن متغير")
            .WithDescription("الرقم بيجي بعد أعلى رقم مستعمل. لمكوّن ثابت: 422 BomNode.NotVariable. إذا المكوّن مرتبط بمكوّنات متغيرة لازم "
                + "compatibility = [{ nodeId, versionIds[] }] فيها إصدار واحد عالأقل من كل مكوّن مرتبط، وبينحفظوا سوا (422 Compatibility.Incomplete). "
                + "materialId: بطاقة المنتج اللي بتنحجز وبتنصرف لهذا الإصدار (اختياري).");
}
