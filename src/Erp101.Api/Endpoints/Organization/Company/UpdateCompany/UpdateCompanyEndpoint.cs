using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Company.Commands.UpdateCompany;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Company.UpdateCompany;

internal sealed class UpdateCompanyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("company", async (UpdateCompanyRequest request, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateCompanyCommand(request.Code, request.Name, version), ct))
                    .ToETagResult(http.Response, c => c.Version);
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Hierarchy)
            .WithSummary("تعديل رمز الشركة واسمها (If-Match)");
}
