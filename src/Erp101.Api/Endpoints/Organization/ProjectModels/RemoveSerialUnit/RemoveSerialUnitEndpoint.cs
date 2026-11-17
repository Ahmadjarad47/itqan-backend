using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.ProjectModels.Commands.RemoveSerialUnit;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.ProjectModels.RemoveSerialUnit;

internal sealed class RemoveSerialUnitEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("models/{id:guid}/units/{unitId:guid}", async (Guid id, Guid unitId, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new RemoveSerialUnitCommand(id, unitId, version), ct)).ToETagResult(http.Response, m => m.Version);
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Models)
            .WithSummary("حذف وحدة (If-Match تبع الموديل)")
            .WithDescription("رقمها ما بيرجع ينستعمل. بيرجّع الموديل مع ETag جديد.");
}
