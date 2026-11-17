using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Operations.Commands.RejectOperationQuality;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Operations.RejectOperationQuality;

internal sealed class RejectOperationQualityEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("operations/{id:guid}/qc/reject", async (
                    Guid id, RejectOperationQualityRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new RejectOperationQualityCommand(id, r.ReworkSequence, r.Note, version), ct))
                    .ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Operations)
            .WithSummary("رفض فحص الجودة وإعادة التشغيل (If-Match)")
            .WithDescription("reworkSequence رقم عملية موجودة بنفس المسار، ≤ رقم هالعملية. هالعملية بتصير rejected ومش منجزة، "
                + "وكل العمليات من reworkSequence وطالع بتصير مش منجزة وتقدّمها ما بيزيد عن 50%.");
}
