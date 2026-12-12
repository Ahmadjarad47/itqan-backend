using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.System.Backups.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.System.Backups.Commands.DeleteBackup;

internal sealed class DeleteBackupCommandHandler(IUserContext user, IAccessService access, IApplicationDbContext db, IBackupService backups)
    : ICommandHandler<DeleteBackupCommand>
{
    public async ValueTask<Result> Handle(DeleteBackupCommand command, CancellationToken cancellationToken)
    {
        var actor = await BackupAdministrator.RequireAsync(user, access, db, cancellationToken); // B1
        return actor.IsFailure ? actor.Error : await backups.DeleteAsync(command.Id, actor.Value, cancellationToken);
    }
}
