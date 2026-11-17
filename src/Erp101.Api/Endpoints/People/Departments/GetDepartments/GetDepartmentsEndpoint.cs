using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Departments.Queries.GetDepartments;
using Mediator;

namespace Erp101.Api.Endpoints.People.Departments.GetDepartments;

internal sealed class GetDepartmentsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("departments", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetDepartmentsQuery(), ct)).ToHttpResult())
            .WithTags(PeopleTags.Departments)
            .WithSummary("كل الأقسام مع عدد الموظفين");
}
