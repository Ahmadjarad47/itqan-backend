using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.System.Backups.Common;
using Erp101.Domain.Backups;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.System.Backups.Commands.CreateBackup;

internal sealed class CreateBackupCommandHandler(IUserContext user, IAccessService access, IApplicationDbContext db, IBackupService backups)
    : ICommandHandler<CreateBackupCommand, BackupManifest>
{
    public async ValueTask<Result<BackupManifest>> Handle(CreateBackupCommand command, CancellationToken cancellationToken)
    {
        var actor = await BackupAdministrator.RequireAsync(user, access, db, cancellationToken); // B1
        return actor.IsFailure ? actor.Error : await backups.StartBackupAsync(actor.Value, cancellationToken);
    }
}
