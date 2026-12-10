using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.FileTypes.Commands.UpdateFileType;
using Erp101.Domain.Files;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Files.FileTypes.UpdateFileType;

internal sealed class UpdateFileTypeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("files/types/{kind}", async (string kind, UpdateFileTypeRequest request, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                if (KebabCaseEnum.ParseQuery<AttachmentKind>(kind, nameof(kind), out var kindProblem) is not { } parsed)
                {
                    return kindProblem ?? Results.BadRequest();
                }

                return (await sender.Send(new UpdateFileTypeCommand(parsed, request.Extensions ?? [], version), ct)).ToETagResult(http.Response, t => t.Version);
            })
            .RequireAuthorization(Permissions.AdminFields)
            .WithTags(FilesTags.Files)
            .WithSummary("تعديل الامتدادات المسموحة لنوع مرفق (If-Match)")
            .WithDescription("Body { extensions: string[] }; If-Match is the version from GET files/types. Each extension is trimmed, lower-cased and loses a leading dot, then must be 1 to 15 letters or digits (400 FileType.InvalidExtension); "
                + "1 to 50 items (400 FileType.Empty | FileType.TooMany), duplicates dropped. kind: drawing2d | model3d | quality | document (unknown 400; image 404 FileType.NotFound). Files already uploaded stay. Needs admin.fields.");
}
