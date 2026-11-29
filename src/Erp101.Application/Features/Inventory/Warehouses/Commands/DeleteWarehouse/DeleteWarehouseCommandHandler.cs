using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Domain.Procurement;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.DeleteWarehouse;

internal sealed class DeleteWarehouseCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks) : ICommandHandler<DeleteWarehouseCommand>
{
    // One transaction: what is checked here stays true until the change is saved (see IDbLocks).
    public async ValueTask<Result> Handle(DeleteWarehouseCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result> RunAsync(DeleteWarehouseCommand command, CancellationToken cancellationToken)
    {
        await locks.LockAsync(WarehouseLocks.Tree, null, cancellationToken); // its sub-warehouses move
        await locks.LockRowAsync<Warehouse>(command.Id, RowLock.Update, cancellationToken); // waits for stock on its way in

        var warehouse = await db.Warehouses.Include(w => w.Shelves).SingleOrDefaultAsync(w => w.Id == command.Id, cancellationToken);
        if (warehouse is null)
        {
            return WarehouseErrors.NotFound;
        }

        if (!warehouse.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var used = await db.StockMovements.AnyAsync(m => m.WarehouseId == warehouse.Id, cancellationToken)
                   || await db.Materials.AnyAsync(m => m.Locations.Any(l => l.WarehouseId == warehouse.Id && l.Quantity > 0), cancellationToken);
        if (used)
        {
            return WarehouseErrors.HasStock; // W3
        }

        if (await db.PurchaseRequests.AnyAsync(
                r => r.WarehouseId == warehouse.Id && !r.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done), cancellationToken))
        {
            return WarehouseErrors.AwaitedByPurchase;
        }

        // Empty storage places designated in this warehouse go with it.
        var designated = await db.Materials.Include(m => m.Locations)
            .Where(m => m.Locations.Any(l => l.WarehouseId == warehouse.Id))
            .ToListAsync(cancellationToken);
        foreach (var material in designated)
        {
            foreach (var place in material.Locations.Where(l => l.WarehouseId == warehouse.Id).ToList())
            {
                material.RemoveEmptyLocation(place.WarehouseId, place.ShelfId);
            }
        }

        var children = await db.Warehouses.Where(w => w.ParentId == warehouse.Id).ToListAsync(cancellationToken);
        foreach (var child in children)
        {
            child.MoveUnder(warehouse.ParentId); // W3
        }

        db.Warehouses.Remove(warehouse);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
