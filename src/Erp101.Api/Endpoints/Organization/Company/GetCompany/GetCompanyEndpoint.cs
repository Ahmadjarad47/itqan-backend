using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Company.Queries.GetCompany;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Company.GetCompany;

internal sealed class GetCompanyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("company", async (ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetCompanyQuery(), ct)).ToETagResult(response, c => c.Version))
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(OrganizationTags.Hierarchy)
            .WithSummary("الشركة (جذر الهيكل، يرجع ETag)");
}
