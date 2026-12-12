using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.System.Maintenance.Queries.GetMaintenanceStatus;

internal sealed class GetMaintenanceStatusQueryHandler(IMaintenanceState state) : IQueryHandler<GetMaintenanceStatusQuery, MaintenanceStatus>
{
    public async ValueTask<Result<MaintenanceStatus>> Handle(GetMaintenanceStatusQuery query, CancellationToken cancellationToken) =>
        await state.GetAsync(cancellationToken);
}
