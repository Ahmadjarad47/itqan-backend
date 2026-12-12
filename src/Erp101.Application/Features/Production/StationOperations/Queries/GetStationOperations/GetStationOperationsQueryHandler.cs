using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.StationOperations.Queries.GetStationOperations;

internal sealed class GetStationOperationsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetStationOperationsQuery, IReadOnlyList<StationOperationResponse>>
{
    public async ValueTask<Result<IReadOnlyList<StationOperationResponse>>> Handle(GetStationOperationsQuery query, CancellationToken cancellationToken)
    {
        var rows = query.WorkstationId is { } station
            ? StationOperationReader.Query(db, o => o.WorkstationId == station)
            : StationOperationReader.Query(db);
        return await rows.ToListAsync(cancellationToken);
    }
}
