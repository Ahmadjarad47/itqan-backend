using System.Linq.Expressions;
using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.StationOperations.Common;

/// <summary>Station operations with their station, by station code then order. A deleted station's operations are left out (the join filters it).</summary>
internal static class StationOperationReader
{
    /// <summary><paramref name="filter"/> narrows the rows before they are shaped (EF cannot filter the shaped record).</summary>
    public static IQueryable<StationOperationResponse> Query(IApplicationDbContext db, Expression<Func<StationOperation, bool>>? filter = null)
    {
        var source = filter is null ? db.StationOperations.AsNoTracking() : db.StationOperations.AsNoTracking().Where(filter);
        return from o in source
               join w in db.Workstations on o.WorkstationId equals w.Id
               orderby w.Code, o.Order
               select new StationOperationResponse(o.Id, o.WorkstationId, w.Code, w.Name, o.Order, o.Name, o.SetupMinutes, o.RunMinutesPerUnit, o.Version);
    }

    public static Task<StationOperationResponse> OneAsync(IApplicationDbContext db, Guid id, CancellationToken cancellationToken) =>
        Query(db, o => o.Id == id).SingleAsync(cancellationToken);

    /// <summary>An operation name is unique within its station (case and surrounding spaces ignored). <paramref name="exceptId"/> is the operation being edited.</summary>
    public static async Task<bool> NameTakenAsync(IApplicationDbContext db, Guid workstationId, string name, Guid? exceptId, CancellationToken cancellationToken)
    {
        var names = await db.StationOperations.AsNoTracking().Where(o => o.WorkstationId == workstationId && o.Id != exceptId).Select(o => o.Name).ToListAsync(cancellationToken);
        return names.Exists(n => string.Equals(n.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The order after the station's last operation (1 for the first).</summary>
    public static async Task<int> NextOrderAsync(IApplicationDbContext db, Guid workstationId, CancellationToken cancellationToken) =>
        (await db.StationOperations.Where(o => o.WorkstationId == workstationId).MaxAsync(o => (int?)o.Order, cancellationToken) ?? 0) + 1;
}
