using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Operations.Commands.DeleteOperation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Operations.DeleteOperation;

internal sealed class DeleteOperationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("operations/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteOperationCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Operations)
            .WithSummary("حذف عملية (If-Match)")
            .WithDescription("مدخلات العمليات التانية اللي كانت تأشّر عليها بتنحذف معها.");
}
