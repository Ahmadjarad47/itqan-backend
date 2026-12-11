using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.Stock.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordReceipt;

internal sealed class RecordReceiptCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time)
    : ICommandHandler<RecordReceiptCommand, StockPostedResponse>
{
    // One transaction: what is checked here stays true until the change is saved (see IDbLocks).
    public async ValueTask<Result<StockPostedResponse>> Handle(RecordReceiptCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<StockPostedResponse>> RunAsync(RecordReceiptCommand command, CancellationToken cancellationToken)
    {
        var held = await WarehouseLocks.HoldAsync(locks, [command.WarehouseId], cancellationToken);
        if (held.IsFailure)
        {
            return held.Error;
        }

        var (material, history) = await StockLoader.LoadAsync(db, locks, command.MaterialId, cancellationToken);
        if (material is null)
        {
            return MaterialErrors.NotFound;
        }

        var place = await MaterialChecks.PlaceExistsAsync(db, command.WarehouseId, command.ShelfId, cancellationToken);
        if (place.IsFailure)
        {
            return place.Error; // S3
        }

        var receipt = StockMovement.Receipt(
            material.Id, command.WarehouseId, command.ShelfId, command.Quantity, command.UnitCost, command.Date, time.GetUtcNow(),
            command.Source, command.DocumentNo, command.Reference, command.ExpiryDate);
        var posted = StockPosting.Post(material, history, [receipt], StockDates.LatestToday(time.GetUtcNow()));
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        db.StockMovements.Add(receipt);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return material.Posted([receipt]);
    }
}
