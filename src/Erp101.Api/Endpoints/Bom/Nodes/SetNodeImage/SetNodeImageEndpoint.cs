using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Nodes.Commands.SetNodeImage;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Nodes.SetNodeImage;

internal sealed class SetNodeImageEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("nodes/{id:guid}/image", async (Guid id, IFormFile file, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                await using var content = file.OpenReadStream();
                var command = new SetNodeImageCommand(id, file.FileName, file.ContentType, file.Length, content, version);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, n => n.Version);
            })
            .DisableAntiforgery()
            .WithMetadata(new BodyLimit(app.ServiceProvider.GetRequiredService<UploadLimit>().MaxBytes))
            .RequireAuthorization(Permissions.BomEdit)
            .WithTags(BomTags.Nodes)
            .WithSummary("Set or replace the component's picture (If-Match)")
            .WithDescription("multipart/form-data with one part named file: png, jpg, jpeg or webp (content type image/png, image/jpeg or image/webp), 1 byte to 2 MB "
                + "(400 File.ExtensionNotAllowed / File.ContentTypeNotAllowed / File.Empty, 413 File.TooLarge). If-Match is the component's version. "
                + "The previous picture, if any, is removed with its stored object. Answers the component with its new ETag and imageId. "
                + "503 File.StorageUnavailable when the object store is down.");
}
