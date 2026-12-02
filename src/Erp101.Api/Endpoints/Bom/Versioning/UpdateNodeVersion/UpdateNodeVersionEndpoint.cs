using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Versioning.Commands.UpdateNodeVersion;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Versioning.UpdateNodeVersion;

internal sealed class UpdateNodeVersionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("versions/{id:guid}", async (Guid id, UpdateNodeVersionRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateNodeVersionCommand(id, r.Description ?? string.Empty, r.MaterialId, r.Retired, version), ct))
                    .ToETagResult(http.Response, v => v.Version);
            })
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Versioning)
            .WithSummary("تعديل إصدار أو سحبه من الاستعمال (If-Match)")
            .WithDescription("retired=true بيسحب الإصدار (ما بيطلع بالاختيار ولا بالتغطية). آخر إصدار فعّال ما بينسحب (422). "
                + "السحب والاسترجاع ما بيكسروا تغطية المواءمة (422 Compatibility.Incomplete).");
}
