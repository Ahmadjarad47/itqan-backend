using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.ProjectModels.Commands.AddSerialUnits;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.ProjectModels.AddSerialUnits;

internal sealed class AddSerialUnitsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("models/{id:guid}/units", async (Guid id, AddSerialUnitsRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new AddSerialUnitsCommand(id, r.Count, version), ct)).ToETagResult(http.Response, m => m.Version);
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Models)
            .WithSummary("إضافة وحدات تسلسلية (If-Match تبع الموديل)")
            .WithDescription("من 1 لـ 50. الترقيم بيكمّل بعد أكبر رقم: <رمز الموديل>-<n>. بيرجّع الموديل كامل مع ETag جديد.");
}
