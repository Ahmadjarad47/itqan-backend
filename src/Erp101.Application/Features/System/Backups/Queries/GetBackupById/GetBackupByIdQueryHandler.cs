using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.System.Backups.Common;
using Erp101.Domain.Backups;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.System.Backups.Queries.GetBackupById;

internal sealed class GetBackupByIdQueryHandler(IUserContext user, IAccessService access, IBackupService backups)
    : IQueryHandler<GetBackupByIdQuery, BackupManifest>
{
    public async ValueTask<Result<BackupManifest>> Handle(GetBackupByIdQuery query, CancellationToken cancellationToken)
    {
        if (await BackupAdministrator.CheckAsync(user, access, cancellationToken) is { } refused) // B1
        {
            return refused;
        }

        return await backups.GetAsync(query.Id, cancellationToken);
    }
}
