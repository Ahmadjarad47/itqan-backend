using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Commands.DeleteNodeImpact;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.DeleteNodeImpact;

internal sealed class DeleteNodeImpactEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("impacts/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteNodeImpactCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Versioning)
            .WithSummary("حذف علاقة تأثير مع مصفوفتها (If-Match)")
            .WithDescription("الإصدارات بتضل. بعد الحذف الطرفين ما عاد يقيّدوا بعض.");
}
