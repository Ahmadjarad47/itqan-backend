using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Operations.Commands.PassOperationQuality;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Operations.PassOperationQuality;

internal sealed class PassOperationQualityEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("operations/{id:guid}/qc/pass", async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new PassOperationQualityCommand(id, version), ct)).ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Operations)
            .WithSummary("قبول فحص الجودة (If-Match)")
            .WithDescription("qcStatus = passed، ورقم إعادة التشغيل بيتمسح.");
}
