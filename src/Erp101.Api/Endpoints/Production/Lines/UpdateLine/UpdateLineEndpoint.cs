using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Lines.Commands.UpdateLine;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Lines.UpdateLine;

internal sealed class UpdateLineEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("production/lines/{id:guid}", async (Guid id, UpdateLineRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateLineCommand(id, r.Code, r.Name, version, r.Kind), ct)).ToETagResult(http.Response, l => l.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Lines)
            .WithSummary("تعديل خط إنتاج (If-Match)")
            .WithDescription("الرمز لو فاضي بيبقى زي ما هو، وkind لو ما انبعتش بيبقى زي ما هو. الاسم فريد: 409 Line.NameTaken، والرمز: 409 Line.CodeTaken.");
}
