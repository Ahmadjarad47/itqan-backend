using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.People.Employees.Queries.GetEmployees;
using Mediator;

namespace Erp101.Api.Endpoints.People.Employees.GetEmployees;

internal sealed class GetEmployeesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("employees", async (
                    ISender sender,
                    CancellationToken ct,
                    string? q = null,
                    Guid? departmentId = null,
                    Guid? roleId = null,
                    bool? active = null,
                    int page = 1,
                    int pageSize = 50) =>
                (await sender.Send(new GetEmployeesQuery(q, departmentId, roleId, active, new PageRequest(page, pageSize)), ct)).ToHttpResult())
            .WithTags(PeopleTags.Employees)
            .WithSummary("الموظفون مع البحث والترقيم")
            .WithDescription("q يبحث في الاسم والمسمى والبريد. pageSize حتى 200.");
}
