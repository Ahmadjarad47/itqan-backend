using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.System.Backups.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.System.Backups.Queries.GetBackups;

internal sealed class GetBackupsQueryHandler(IUserContext user, IAccessService access, IBackupService backups) : IQueryHandler<GetBackupsQuery, BackupList>
{
    public async ValueTask<Result<BackupList>> Handle(GetBackupsQuery query, CancellationToken cancellationToken)
    {
        if (await BackupAdministrator.CheckAsync(user, access, cancellationToken) is { } refused) // B1
        {
            return refused;
        }

        return await backups.ListAsync(cancellationToken);
    }
}
