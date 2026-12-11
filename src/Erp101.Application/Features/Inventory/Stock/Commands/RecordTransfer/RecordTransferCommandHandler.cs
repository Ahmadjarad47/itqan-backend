using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.Stock.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordTransfer;

internal sealed class RecordTransferCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time)
    : ICommandHandler<RecordTransferCommand, StockPostedResponse>
{
    // One transaction: what is checked here stays true until the change is saved (see IDbLocks).
    public async ValueTask<Result<StockPostedResponse>> Handle(RecordTransferCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<StockPostedResponse>> RunAsync(RecordTransferCommand command, CancellationToken cancellationToken)
    {
        if (command.FromWarehouseId == command.ToWarehouseId && command.FromShelfId == command.ToShelfId)
        {
            return StockErrors.SameLocation;
        }

        var held = await WarehouseLocks.HoldAsync(locks, [command.FromWarehouseId, command.ToWarehouseId], cancellationToken);
        if (held.IsFailure)
        {
            return held.Error;
        }

        var (material, history) = await StockLoader.LoadAsync(db, locks, command.MaterialId, cancellationToken);
        if (material is null)
        {
            return MaterialErrors.NotFound;
        }

        foreach (var (warehouseId, shelfId) in new[] { (command.FromWarehouseId, command.FromShelfId), (command.ToWarehouseId, command.ToShelfId) })
        {
            var place = await MaterialChecks.PlaceExistsAsync(db, warehouseId, shelfId, cancellationToken);
            if (place.IsFailure)
            {
                return place.Error; // S3
            }
        }

        var now = time.GetUtcNow();
        var transferId = Guid.CreateVersion7();
        StockMovement[] legs =
        [
            StockMovement.TransferLeg(material.Id, transferId, command.FromWarehouseId, command.FromShelfId, -command.Quantity, command.Date, now, command.Reference),
            StockMovement.TransferLeg(material.Id, transferId, command.ToWarehouseId, command.ToShelfId, command.Quantity, command.Date, now, command.Reference),
        ];
        var posted = StockPosting.Post(material, history, legs, StockDates.LatestToday(time.GetUtcNow())); // S2 on the out leg, S6
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        db.StockMovements.AddRange(legs);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return material.Posted(legs);
    }
}
