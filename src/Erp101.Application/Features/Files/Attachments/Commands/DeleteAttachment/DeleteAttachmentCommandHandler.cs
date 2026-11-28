using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Commands.DeleteAttachment;

internal sealed class DeleteAttachmentCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IUserContext user, IAccessService access)
    : ICommandHandler<DeleteAttachmentCommand>
{
    public async ValueTask<Result> Handle(DeleteAttachmentCommand command, CancellationToken cancellationToken)
    {
        var attachment = await db.Attachments.SingleOrDefaultAsync(a => a.Id == command.Id, cancellationToken);
        if (attachment is null)
        {
            return FileErrors.NotFound;
        }

        var allowed = await AttachmentAccess.RequireAsync(db, user, access, attachment.OwnerType, attachment.OwnerId, edit: true, cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error;
        }

        if (attachment.Kind == AttachmentKind.Image)
        {
            return FileErrors.UseImageEndpoint; // spec 10, I3: the component keeps a pointer to it
        }

        if (!attachment.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        db.Attachments.Remove(attachment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
