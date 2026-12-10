using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Attachments.Commands.UploadAttachment;
using Erp101.Domain.Files;
using Erp101.Domain.Procurement;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Erp101.Api.Endpoints.Files.Attachments.UploadAttachment;

internal sealed class UploadAttachmentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("files", async (
                    IFormFile file,
                    [FromForm] string ownerType,
                    [FromForm] Guid ownerId,
                    [FromForm] string? subKey,
                    [FromForm] string? kind,
                    [FromForm] Guid? subId,
                    [FromForm] Guid? folderId,
                    ISender sender,
                    HttpResponse response,
                    CancellationToken ct) =>
            {
                if (KebabCaseEnum.ParseQuery<AttachmentOwnerType>(ownerType, nameof(ownerType), out var ownerProblem) is not { } owner)
                {
                    return ownerProblem ?? Results.BadRequest();
                }

                var stage = KebabCaseEnum.ParseQuery<PurchaseStageKey>(subKey, nameof(subKey), out var stageProblem);
                if (stageProblem is not null)
                {
                    return stageProblem;
                }

                var parsedKind = KebabCaseEnum.ParseQuery<AttachmentKind>(kind, nameof(kind), out var kindProblem);
                if (kindProblem is not null)
                {
                    return kindProblem;
                }

                await using var content = file.OpenReadStream();
                var command = new UploadAttachmentCommand(owner, ownerId, stage, parsedKind, file.FileName, file.ContentType, file.Length, content, subId, folderId);
                return (await sender.Send(command, ct)).ToCreatedETagResult(response, a => a.Version, a => $"/api/v1/files/{a.Id}");
            })
            .DisableAntiforgery()
            .WithMetadata(new BodyLimit(app.ServiceProvider.GetRequiredService<UploadLimit>().MaxBytes))
            .WithTags(FilesTags.Files)
            .WithSummary("Upload a file")
            .WithDescription("multipart/form-data: file, ownerType (bom-node | material | purchase | stock-movement | task), ownerId, subKey (the purchase stage, only for purchase), subId (a contact under rfq-sent, a quote under options-presented, or an award under po-created | delivered | quality-control), "
                + "kind (drawing2d / model3d / quality / document; the first three only for components; left out: a component file takes the first of drawing2d, model3d, quality, document whose list holds its extension, 400 File.ExtensionNotAllowed when none does; any other owner's file is a document), folderId (a folder of the same component, omit for its top level; 404 Folder.NotFound). "
                + "Needs the owner's edit permission (component bom.edit, card and stock movement inventory.manage, purchase procurement.manage, task: its assignee or tasks.manage). "
                + "The allowed extensions of each kind are set by an administrator (see GET files/types); an extension outside the list is 400 File.ExtensionNotAllowed. "
                + "The component picture (kind image) is not uploaded here: use PUT nodes/{id}/image (400 File.UseImageEndpoint). Up to 50 MB (413 File.TooLarge) and 100 files per owner (a component: per folder or the top level; 409 File.TooMany). A DWG starts with previewStatus pending. The owner's version does not change.");
}
