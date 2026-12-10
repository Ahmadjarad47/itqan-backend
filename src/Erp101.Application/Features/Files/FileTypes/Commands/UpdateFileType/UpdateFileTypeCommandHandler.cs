using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.FileTypes.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.FileTypes.Commands.UpdateFileType;

internal sealed class UpdateFileTypeCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateFileTypeCommand, FileTypeResponse>
{
    public async ValueTask<Result<FileTypeResponse>> Handle(UpdateFileTypeCommand command, CancellationToken cancellationToken)
    {
        if (command.Kind == AttachmentKind.Image)
        {
            return FileTypeErrors.NotFound;
        }

        var rule = await db.FileTypeRules.SingleOrDefaultAsync(r => r.Kind == command.Kind, cancellationToken);
        if (rule is null)
        {
            return FileTypeErrors.NotFound;
        }

        if (!rule.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var updated = rule.Update(command.Extensions); // F1, F2
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return rule.ToResponse();
    }
}
