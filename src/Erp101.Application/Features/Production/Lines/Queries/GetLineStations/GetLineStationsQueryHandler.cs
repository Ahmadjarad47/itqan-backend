using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Lines.Queries.GetLineStations;

internal sealed class GetLineStationsQueryHandler(IApplicationDbContext db, TimeProvider time)
    : IQueryHandler<GetLineStationsQuery, IReadOnlyList<LineStation>>
{
    public async ValueTask<Result<IReadOnlyList<LineStation>>> Handle(GetLineStationsQuery query, CancellationToken cancellationToken)
    {
        if (!await db.Lines.AnyAsync(l => l.Id == query.LineId, cancellationToken))
        {
            return LineErrors.NotFound;
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var stations = await db.Workstations.AsNoTracking()
            .Include(w => w.Rates)
            .Where(w => w.LineId == query.LineId)
            .OrderBy(w => w.Code)
            .ToListAsync(cancellationToken);
        var ids = stations.Select(w => w.Id).ToList();
        var operations = (await StationOperationReader.Query(db, o => ids.Contains(o.WorkstationId)).ToListAsync(cancellationToken))
            .ToLookup(o => o.WorkstationId);
        return stations.Select(w => new LineStation(w.Id, w.Code, w.Name, w.RateOn(today), [.. operations[w.Id]])).ToList();
    }
}
