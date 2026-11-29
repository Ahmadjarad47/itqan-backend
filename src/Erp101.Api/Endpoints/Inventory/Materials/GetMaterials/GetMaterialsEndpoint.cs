using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;
using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialsFull;
using Erp101.Domain.Inventory;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.GetMaterials;

internal sealed class GetMaterialsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("materials", async (
                    ISender sender,
                    CancellationToken ct,
                    string? q = null,
                    string? kind = null,
                    Guid? categoryId = null,
                    Guid? warehouseId = null,
                    string? level = null,
                    string? view = null,
                    Guid? natureId = null,
                    string? sort = null,
                    string? code = null,
                    int page = 1,
                    int pageSize = 50) =>
            {
                var parsedKind = KebabCaseEnum.ParseQuery<MaterialKind>(kind, nameof(kind), out var problem);
                if (problem is not null)
                {
                    return problem;
                }

                var parsedLevel = KebabCaseEnum.ParseQuery<StockLevel>(level, nameof(level), out problem);
                if (problem is not null)
                {
                    return problem;
                }

                var full = ListView.IsFull(view, out problem);
                if (problem is not null)
                {
                    return problem;
                }

                var query = new GetMaterialsQuery(q, parsedKind, categoryId, warehouseId, parsedLevel, new PageRequest(page, pageSize), natureId, sort, code);
                return full
                    ? (await sender.Send(new GetMaterialsFullQuery(query), ct)).ToHttpResult()
                    : (await sender.Send(query, ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Materials)
            .WithSummary("بطاقات المنتجات مع البحث والترقيم")
            .WithDescription("q بالرمز أو الاسم أو الملاحظات. code: رمز مطابق تماماً. kind: raw | consumable | purchased. level: empty | low | ok | over. natureId: التصنيف. "
                + "sort: code | name | stock | value، و'-' بالأول بيعكس. "
                + "warehouseId بيشمل فروعه، وwarehouseStock هو الرصيد فيه. "
                + "view=full: كل عنصر هو نفس رد GET materials/{id} (المواقع locations والنسخة version) بدل صف القائمة، والترقيم نفسه.");
}
