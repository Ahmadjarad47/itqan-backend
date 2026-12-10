using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Reports.Queries.GetBranchReport;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Reports.GetBranchReport;

internal sealed class GetBranchReportEndpoint : IEndpoint
{
    private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("nodes/{id:guid}/report", async (Guid id, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(new GetBranchReportQuery(id), ct);
                return result.IsSuccess
                    ? Results.File(result.Value.Content, XlsxContentType, result.Value.FileName)
                    : result.Error.ToProblem();
            })
            .RequireAuthorization(Permissions.ProjectsView)
            .RequireRateLimiting(RateLimits.Heavy)
            .WithTags(ReportsTags.Reports)
            .WithSummary("تقرير إنجاز الفرع (Excel)")
            .WithDescription("ملف xlsx: ملخص عام، ثم ورقة لكل فرع مباشر، ثم المهام والمشتريات. أعمدة وأقسام الكلفة بدون costing.view تختفي. "
                + "اسم الملف في Content-Disposition.");
}
