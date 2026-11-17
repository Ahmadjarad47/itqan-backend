using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Employees.Queries.GetEmployeeById;
using Mediator;

namespace Erp101.Api.Endpoints.People.Employees.GetEmployeeById;

internal sealed class GetEmployeeByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("employees/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetEmployeeByIdQuery(id), ct)).ToETagResult(response, e => e.Version))
            .WithTags(PeopleTags.Employees)
            .WithSummary("موظف واحد (يرجع ETag)");
}
