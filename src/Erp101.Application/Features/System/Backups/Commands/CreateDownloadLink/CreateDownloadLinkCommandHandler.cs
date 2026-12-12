using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.System.Backups.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.System.Backups.Commands.CreateDownloadLink;

internal sealed class CreateDownloadLinkCommandHandler(IUserContext user, IAccessService access, IApplicationDbContext db, IBackupService backups)
    : ICommandHandler<CreateDownloadLinkCommand, BackupDownloadLink>
{
    public async ValueTask<Result<BackupDownloadLink>> Handle(CreateDownloadLinkCommand command, CancellationToken cancellationToken)
    {
        var actor = await BackupAdministrator.RequireAsync(user, access, db, cancellationToken); // B1
        return actor.IsFailure ? actor.Error : await backups.CreateDownloadLinkAsync(command.Id, actor.Value, cancellationToken);
    }
}
