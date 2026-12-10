using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Projects.Queries.GetProductionCopyPreview;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Projects.GetProductionCopyPreview;

internal sealed class GetProductionCopyPreviewEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("projects/{id:guid}/production-copy/preview", async (Guid id, ISender sender, CancellationToken ct, string? code = null) =>
                (await sender.Send(new GetProductionCopyPreviewQuery(id, code), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Projects)
            .WithSummary("معاينة إرسال قالب للإنتاج (ما بيُحفظ شي)")
            .WithDescription("بيرجع عدّاد ما سيُنسخ (nodeCount, variableCount, versionCount, impactCount, fileCount, fileBytes, operationCount) والبادئة الجديدة prefix "
                + "ورموز المكوّنات المتعارضة conflicts لما يُرسَل code.");
}
