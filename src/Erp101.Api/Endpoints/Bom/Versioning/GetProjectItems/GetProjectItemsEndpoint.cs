using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Queries.GetProjectItems;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.GetProjectItems;

internal sealed class GetProjectItemsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("projects/{id:guid}/items", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetProjectItemsQuery(id), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(BomTags.Versioning)
            .WithSummary("جدول عناصر المشروع المسطّح")
            .WithDescription("كل مكوّن بترتيب الشجرة: الكود، الاسم، المستوى، الثبات (fixed | variable | null)، الدور (influencer | affected | null)، "
                + "المعايير، أكواد الإصدارات الفعّالة (ATL144_v1)، وعدد علاقات التأثير.");
}
