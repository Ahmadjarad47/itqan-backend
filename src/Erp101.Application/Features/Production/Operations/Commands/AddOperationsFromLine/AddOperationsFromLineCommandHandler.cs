using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Operations.Commands.AddOperationsFromLine;

internal sealed class AddOperationsFromLineCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<AddOperationsFromLineCommand, IReadOnlyList<OperationResponse>>
{
    /// <summary>The planned hours of a new operation (as CreateOperation).</summary>
    private const decimal DefaultPlannedHours = 8;

    public async ValueTask<Result<IReadOnlyList<OperationResponse>>> Handle(AddOperationsFromLineCommand command, CancellationToken cancellationToken)
    {
        var route = await RouteLoader.ForNodeAsync(db, command.NodeId, forChange: false, cancellationToken);
        if (route is null)
        {
            return BomNodeErrors.NotFound;
        }

        if (!route.Node.Decision.IsInHouse())
        {
            return OperationErrors.NotMakeComponent; // S7
        }

        var line = await db.Lines.AsNoTracking().SingleOrDefaultAsync(l => l.Id == command.LineId, cancellationToken);
        if (line is null)
        {
            return LineErrors.NotFound; // S9
        }

        // An external line is a contractor: its operations are done at that subcontractor, named after the line.
        var external = line.Kind == LineKind.External;

        if (command.Stations.Count == 0)
        {
            return LineRouteErrors.Empty; // S8
        }

        var ids = command.Stations.Select(s => s.WorkstationId).ToList();
        var stations = await db.Workstations.AsNoTracking()
            .Include(w => w.Rates)
            .Where(w => ids.Contains(w.Id))
            .ToDictionaryAsync(w => w.Id, cancellationToken);
        var stationOperations = (await db.StationOperations.AsNoTracking().Where(o => ids.Contains(o.WorkstationId)).ToListAsync(cancellationToken))
            .ToLookup(o => o.WorkstationId);

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var whole = route.Route.ToList();
        var added = new List<RoutingOperation>();
        foreach (var pick in command.Stations)
        {
            if (!stations.TryGetValue(pick.WorkstationId, out var station) || station.LineId != command.LineId)
            {
                return LineRouteErrors.StationNotInLine; // S9
            }

            var ticked = (pick.OperationIds ?? []).ToHashSet();
            var own = stationOperations[station.Id].ToList();
            if (!ticked.All(id => own.Exists(o => o.Id == id)))
            {
                return LineRouteErrors.OperationNotInStation; // S10
            }

            // S3: the ticked operations in the station's order; S4: none ticked = one operation named after the station.
            var templates = own.Where(o => ticked.Contains(o.Id)).OrderBy(o => o.Order)
                .Select(o => (o.Name, o.SetupMinutes, o.RunMinutesPerUnit))
                .ToList();
            if (templates.Count == 0)
            {
                templates.Add((station.Name, StationOperation.DefaultSetupMinutes, StationOperation.DefaultRunMinutesPerUnit));
            }

            var machineRate = external ? 0 : station.RateOn(today); // L4: the station's price of today, kept by the operation; a contractor is paid by unit cost, not by machine
            foreach (var (name, setup, run) in templates)
            {
                var (start, finish) = Routing.DefaultWindow(whole, today); // R6: chained after the previous one
                var plan = new OperationPlan(
                    Routing.NextSequence(whole), // R2: last + 10
                    name,
                    string.Empty,
                    external ? OperationLocation.External : OperationLocation.Internal,
                    station.Id,
                    DepartmentId: null,
                    CompanyHourlyRate: 0,
                    Subcontractor: external ? line.Name : string.Empty,
                    ExternalUnitCost: 0,
                    start,
                    finish,
                    DefaultPlannedHours,
                    setup,
                    run,
                    Instructions: string.Empty,
                    OperationCostMode.Hourly,
                    LumpUnitCost: 0,
                    machineRate,
                    WorkerHourlyRate: 0);
                var operation = RoutingOperation.Create(route.Node.Id, plan);
                whole.Add(operation);
                added.Add(operation);
            }
        }

        // S5: at the end of the route, so no group is cut (L12); one save, one transaction.
        db.Operations.AddRange(added);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return added.Select(o => o.ToResponse(route.LotSize)).ToList();
    }
}
