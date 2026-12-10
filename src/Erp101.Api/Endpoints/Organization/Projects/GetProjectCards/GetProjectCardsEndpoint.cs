using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Organization.Projects.Queries.GetProjectCards;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Projects.GetProjectCards;

internal sealed class GetProjectCardsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("projects/cards", async (
                    ISender sender, CancellationToken ct, Guid? programId = null, bool withoutProgram = false, string? kind = null, int page = 1, int pageSize = 12) =>
                {
                    var parsedKind = KebabCaseEnum.ParseQuery<ProjectKind>(kind, nameof(kind), out var problem);
                    return problem ?? (await sender.Send(new GetProjectCardsQuery(programId, withoutProgram, parsedKind ?? ProjectKind.Template, new PageRequest(page, pageSize)), ct)).ToHttpResult();
                })
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(OrganizationTags.Projects)
            .WithSummary("بطاقات المشاريع مع التقدّم والتكلفة")
            .WithDescription("مرتّبة بالرمز ومقسّمة صفحات. counts لكل المشاريع ولكل برنامج. unitCost بيرجع null بدون صلاحية costing.view.");
}
