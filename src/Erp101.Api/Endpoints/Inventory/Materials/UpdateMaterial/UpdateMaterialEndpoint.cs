using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Materials.Commands.UpdateMaterial;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.UpdateMaterial;

internal sealed class UpdateMaterialEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("materials/{id:guid}", async (Guid id, UpdateMaterialRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new UpdateMaterialCommand(
                    id, r.Code, r.Name, r.Kind, r.Unit, r.MinStock, r.MaxStock, r.CategoryId, r.NatureId, r.CostMethod, r.MarginType, r.MarginValue,
                    r.Notes ?? string.Empty, version);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, m => m.Version);
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Materials)
            .WithSummary("تعديل بطاقة منتج (If-Match)")
            .WithDescription("تغيير طريقة التقييم بيعيد حساب تكلفة الوحدة من كل التاريخ. الرصيد ما بيتعدّل من هون، بس بالحركات.");
}
