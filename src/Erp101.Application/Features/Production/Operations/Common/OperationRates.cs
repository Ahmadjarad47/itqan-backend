using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Operations.Common;

/// <summary>What an operation records about prices when it is saved (spec 12, L4 to L7b). The prices belong to the operation from then on.</summary>
internal static class OperationRates
{
    /// <summary>
    /// The machine's hourly price for the operation: only on the factory floor. A price sent by the client is kept as it is (L4). Without one,
    /// an operation that keeps its station keeps its price (L5), and one that picks a station takes that station's price of today (L4). No
    /// station means a manual price, 0 by default (L6).
    /// </summary>
    public static async Task<decimal> MachineRateAsync(
        IApplicationDbContext db,
        OperationLocation location,
        Guid? workstationId,
        decimal? requested,
        RoutingOperation? current,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        if (location != OperationLocation.Internal)
        {
            return 0;
        }

        if (requested is { } price)
        {
            return price;
        }

        if (workstationId is not { } id)
        {
            return 0;
        }

        if (current is not null && current.WorkstationId == id)
        {
            return current.MachineHourlyRate; // L5
        }

        var station = await db.Workstations.AsNoTracking().Include(w => w.Rates).SingleOrDefaultAsync(w => w.Id == id, cancellationToken);
        return station?.RateOn(today) ?? 0; // L4 (a station that does not exist is refused by OperationChecks)
    }
}
