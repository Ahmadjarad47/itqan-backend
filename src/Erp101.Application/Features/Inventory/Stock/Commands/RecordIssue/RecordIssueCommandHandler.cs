using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;
using Erp101.Application.Features.Inventory.Stock.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordIssue;

internal sealed class RecordIssueCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time)
    : ICommandHandler<RecordIssueCommand, StockPostedResponse>
{
    // One transaction holding the card's lock (StockLoader): concurrent issues of one card queue up instead of failing.
    public async ValueTask<Result<StockPostedResponse>> Handle(RecordIssueCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<StockPostedResponse>> RunAsync(RecordIssueCommand command, CancellationToken cancellationToken)
    {
        var (material, history) = await StockLoader.LoadAsync(db, locks, command.MaterialId, cancellationToken);
        if (material is null)
        {
            return MaterialErrors.NotFound;
        }

        IReadOnlyList<(Guid WarehouseId, Guid? ShelfId, decimal Quantity)> legs;
        if (command.WarehouseId is { } warehouseId)
        {
            var place = await MaterialChecks.PlaceExistsAsync(db, warehouseId, command.ShelfId, cancellationToken);
            if (place.IsFailure)
            {
                return place.Error; // S3
            }

            legs = [(warehouseId, command.ShelfId, command.Quantity)];
        }
        else if (material.PlanDeduction(command.Quantity) is { } planned)
        {
            legs = planned;
        }
        else
        {
            return StockErrors.Insufficient(material.Stock); // S2
        }

        var now = time.GetUtcNow();
        var movements = legs
            .Select(leg => StockMovement.Outgoing(
                material.Id, command.Type, leg.WarehouseId, leg.ShelfId, leg.Quantity, command.Date, now,
                command.DocumentNo, command.Reference, command.SellPrice))
            .ToList();
        var held = await OrderConsumption.TakeAsync(db, material.Id, command.Quantity, command.ProductionOrderId, projectId: null, cancellationToken); // spec 13, C24
        if (held.IsFailure)
        {
            return held.Error;
        }

        var posted = StockPosting.Post(material, history, movements, StockDates.LatestToday(time.GetUtcNow()), held.Value); // C23
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        material.AddReserved(-held.Value);

        db.StockMovements.AddRange(movements);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return material.Posted(movements);
    }
}
