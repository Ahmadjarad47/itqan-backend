using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.ProductionOrders.Queries.ResolveConfiguration;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.ProductionOrders.ResolveConfiguration;

internal sealed class ResolveConfigurationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("projects/{id:guid}/configurations/resolve", async (Guid id, ResolveConfigurationRequest r, ISender sender, CancellationToken ct) =>
                (await sender.Send(new ResolveConfigurationQuery(id, r.Selections ?? [], r.Quantity ?? 1), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(InventoryTags.ProductionOrders)
            .WithSummary("معاينة تهيئة المنتج (ما بيحفظ شي)")
            .WithDescription("selections = [{ nodeId, versionId }] (جزئية مسموحة). بيرجع لكل مكوّن متغير: الإصدارات والمتاح منها (تقاطع المتوافق مع المؤثرات المختارة)، "
                + "والمختار (تلقائي لما يكون متاح واحد، والمقترح الأحدث لما يكونوا أكتر)، والحالة (selected | choose | conflict | waiting | invalid) ومع التعارض المؤثرات اللي سببته. "
                + "إذا التهيئة كاملة بيرجع كمان requirements (المطلوب والمتاح والناقص لكل بطاقة) وunchecked (قطع بلا بطاقة) وwarnings (تحت الحد الأدنى بعد الحجز).");
}
