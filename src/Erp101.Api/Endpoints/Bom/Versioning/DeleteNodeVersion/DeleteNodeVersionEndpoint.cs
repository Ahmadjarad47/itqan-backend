using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Commands.DeleteNodeVersion;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.DeleteNodeVersion;

internal sealed class DeleteNodeVersionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("versions/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteNodeVersionCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Versioning)
            .WithSummary("حذف إصدار غير مستعمل (If-Match)")
            .WithDescription("المستعمل بتهيئة إنتاج: 409 NodeVersion.InUse (بيتسحب بدل ما ينحذف). آخر إصدار فعّال: 422.");
}
