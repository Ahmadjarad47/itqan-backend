using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Backups;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.System.Backups.Commands.DownloadBackup;

internal sealed class DownloadBackupCommandHandler(IBackupService backups) : ICommandHandler<DownloadBackupCommand, BackupDownload>
{
    public async ValueTask<Result<BackupDownload>> Handle(DownloadBackupCommand command, CancellationToken cancellationToken) =>
        string.IsNullOrWhiteSpace(command.Token) ? BackupErrors.LinkInvalid : await backups.OpenDownloadAsync(command.Token, cancellationToken);
}
