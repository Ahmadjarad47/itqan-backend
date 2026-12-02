using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Workstations.Commands.AddWorkstationRate;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Workstations.AddWorkstationRate;

internal sealed class AddWorkstationRateEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("workstations/{id:guid}/rates", async (Guid id, AddWorkstationRateRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new AddWorkstationRateCommand(id, r.Rate, r.EffectiveFrom, version), ct)).ToETagResult(http.Response, w => w.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Workstations)
            .WithSummary("سعر جديد للمحطة من تاريخ (If-Match)")
            .WithDescription("بينضاف سطر جديد، والأسعار القديمة بتضل. السعر الساري = آخر سطر تاريخه ≤ اليوم. تاريخ فيه سعر 409 Workstation.RateDateTaken. "
                + "تغيير سعر المحطة ما بيغيّر العمليات الموجودة (كل عملية بتحتفظ بسعرها).");
}
