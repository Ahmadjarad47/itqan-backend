using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Attachments.Commands.StartOfficeSession;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Attachments.StartOfficeSession;

internal sealed class StartOfficeSessionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("files/{id:guid}/office/session", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new StartOfficeSessionCommand(id), ct)).ToHttpResult())
            .WithTags(FilesTags.Files)
            .WithSummary("Open a file in the Office editor")
            .WithDescription("Returns { documentServerUrl, config, token }: the OnlyOffice editor config (signed; config.token is the same token). Mode edit for a caller with the owner's "
                + "edit permission and a docx, xlsx or pptx file, otherwise view. 404 File.OfficeNotAvailable when the editor is switched off or the file is not an Office document.");
}
