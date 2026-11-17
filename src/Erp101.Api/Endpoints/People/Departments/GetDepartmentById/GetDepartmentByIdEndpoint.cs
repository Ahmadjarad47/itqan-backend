using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Departments.Queries.GetDepartmentById;
using Mediator;

namespace Erp101.Api.Endpoints.People.Departments.GetDepartmentById;

internal sealed class GetDepartmentByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("departments/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetDepartmentByIdQuery(id), ct)).ToETagResult(response, d => d.Version))
            .WithTags(PeopleTags.Departments)
            .WithSummary("قسم واحد (يرجع ETag)");
}
