using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.FileTypes.Queries.GetFileTypes;
using Mediator;

namespace Erp101.Api.Endpoints.Files.FileTypes.GetFileTypes;

internal sealed class GetFileTypesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("files/types", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetFileTypesQuery(), ct)).ToHttpResult())
            .RequireAuthorization()
            .WithTags(FilesTags.Files)
            .WithSummary("أنواع الملفات المسموحة لكل نوع مرفق")
            .WithDescription("[{ kind (drawing2d | model3d | quality | document), label, extensions[], version }] in kind order. Any signed-in user. The component picture (image) has fixed rules and is not listed.");
}
