using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Abstractions.Office;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Commands.StartOfficeSession;

internal sealed class StartOfficeSessionCommandHandler(IApplicationDbContext db, IUserContext user, IAccessService access, IOfficeTokens tokens, OfficeSettings office)
    : ICommandHandler<StartOfficeSessionCommand, OfficeSessionResponse>
{
    public async ValueTask<Result<OfficeSessionResponse>> Handle(StartOfficeSessionCommand command, CancellationToken cancellationToken)
    {
        var attachment = await db.Attachments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == command.Id, cancellationToken);
        if (attachment is null)
        {
            return FileErrors.NotFound;
        }

        var viewer = await AttachmentAccess.RequireAsync(db, user, access, attachment.OwnerType, attachment.OwnerId, edit: false, cancellationToken);
        if (viewer.IsFailure)
        {
            return viewer.Error;
        }

        var editor = OfficeDocuments.EditorOf(attachment.FileName);
        if (!office.Enabled || editor is null)
        {
            return FileErrors.OfficeNotAvailable; // O3
        }

        // O1: edit mode only for someone who may change the files of this owner, and an editable type.
        var canEdit = OfficeDocuments.CanEdit(attachment.FileName)
            && (await AttachmentAccess.RequireAsync(db, user, access, attachment.OwnerType, attachment.OwnerId, edit: true, cancellationToken)).IsSuccess;

        var userId = viewer.Value;
        var userName = await db.Employees.AsNoTracking().Where(e => e.Id == userId).Select(e => e.Name).SingleOrDefaultAsync(cancellationToken) ?? string.Empty;
        var api = office.ApiInternalUrl.TrimEnd('/');
        var content = $"{api}/api/v1/files/{attachment.Id}/office/content?t={Uri.EscapeDataString(tokens.Issue(attachment.Id, OfficePurpose.Content, userId))}";
        var callback = $"{api}/api/v1/files/{attachment.Id}/office/callback?t={Uri.EscapeDataString(tokens.Issue(attachment.Id, OfficePurpose.Callback, userId))}";

        var config = new Dictionary<string, object?>
        {
            ["document"] = new Dictionary<string, object?>
            {
                ["fileType"] = AttachmentRules.ExtensionOf(attachment.FileName),
                ["key"] = $"{attachment.Id}-{attachment.Version}",
                ["title"] = attachment.FileName,
                ["url"] = content,
                ["permissions"] = new Dictionary<string, object?> { ["edit"] = canEdit, ["download"] = true },
            },
            ["documentType"] = editor,
            ["editorConfig"] = new Dictionary<string, object?>
            {
                ["mode"] = canEdit ? "edit" : "view",
                ["lang"] = "ar",
                ["callbackUrl"] = callback,
                ["user"] = new Dictionary<string, object?> { ["id"] = userId.ToString(), ["name"] = userName },
            },
        };

        var token = tokens.SignEditorConfig(config);
        config["token"] = token;
        return new OfficeSessionResponse(office.PublicPath, config, token);
    }
}
