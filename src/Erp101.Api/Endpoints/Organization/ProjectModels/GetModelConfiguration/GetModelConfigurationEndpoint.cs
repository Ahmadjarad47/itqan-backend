using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.ProjectModels.Queries.GetModelConfiguration;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.ProjectModels.GetModelConfiguration;

internal sealed class GetModelConfigurationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("models/{id:guid}/configuration", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetModelConfigurationQuery(id), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(OrganizationTags.Models)
            .WithSummary("الشجرة المجمّدة للموديل")
            .WithDescription("نسخة من الشجرة وقت إنشاء التهيئة: الكود والاسم والكمية والإصدار المختار لكل مكوّن. ما بتتأثر بتعديل الشجرة بعدين. موديل يدوي: items فاضية.");
}
