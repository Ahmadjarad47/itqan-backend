using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.Stock.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordAdjustment;

internal sealed class RecordAdjustmentCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<RecordAdjustmentCommand, StockPostedResponse>
{
    public async ValueTask<Result<StockPostedResponse>> Handle(RecordAdjustmentCommand command, CancellationToken cancellationToken)
    {
        var (material, history) = await StockLoader.LoadAsync(db, command.MaterialId, cancellationToken);
        if (material is null)
        {
            return MaterialErrors.NotFound;
        }

        var place = await MaterialChecks.PlaceExistsAsync(db, command.WarehouseId, command.ShelfId, cancellationToken);
        if (place.IsFailure)
        {
            return place.Error; // S3
        }

        var difference = command.CountedQuantity - material.QuantityAt(command.WarehouseId, command.ShelfId);
        if (difference == 0)
        {
            return StockErrors.NoDifference;
        }

        var adjustment = StockMovement.Adjustment(
            material.Id, command.WarehouseId, command.ShelfId, difference, material.UnitCost, command.Date, time.GetUtcNow(), command.Reference);
        var posted = StockPosting.Post(material, history, [adjustment], StockDates.LatestToday(time.GetUtcNow())); // S5
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        db.StockMovements.Add(adjustment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return material.Posted([adjustment]);
    }
}
