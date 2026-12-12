using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.System.Backups.Common;
using Erp101.Domain.Backups;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.System.Backups.Commands.RestoreBackup;

internal sealed class RestoreBackupCommandHandler(IUserContext user, IAccessService access, IApplicationDbContext db, IBackupService backups)
    : ICommandHandler<RestoreBackupCommand, RestoreStartedResponse>
{
    public async ValueTask<Result<RestoreStartedResponse>> Handle(RestoreBackupCommand command, CancellationToken cancellationToken)
    {
        var actor = await BackupAdministrator.RequireAsync(user, access, db, cancellationToken); // B1
        if (actor.IsFailure)
        {
            return actor.Error;
        }

        var found = await backups.GetAsync(command.Id, cancellationToken);
        if (found.IsFailure)
        {
            return found.Error;
        }

        if (!found.Value.IsReady)
        {
            return BackupErrors.NotReady; // B5
        }

        if (!string.Equals(command.ConfirmName?.Trim(), found.Value.Name, StringComparison.Ordinal))
        {
            return BackupErrors.ConfirmationMismatch; // B6
        }

        var started = await backups.StartRestoreAsync(command.Id, actor.Value, cancellationToken); // B2, B4, B7, B8
        return started.IsFailure ? started.Error : new RestoreStartedResponse(started.Value);
    }
}
