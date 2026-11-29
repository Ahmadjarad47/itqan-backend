using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.RemoveShelf;

internal sealed class RemoveShelfCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks)
    : ICommandHandler<RemoveShelfCommand, WarehouseResponse>
{
    // One transaction: what is checked here stays true until the change is saved (see IDbLocks).
    public async ValueTask<Result<WarehouseResponse>> Handle(RemoveShelfCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<WarehouseResponse>> RunAsync(RemoveShelfCommand command, CancellationToken cancellationToken)
    {
        await locks.LockRowAsync<Warehouse>(command.WarehouseId, RowLock.Update, cancellationToken);

        var warehouse = await db.Warehouses.Include(w => w.Shelves).SingleOrDefaultAsync(w => w.Id == command.WarehouseId, cancellationToken);
        if (warehouse is null)
        {
            return WarehouseErrors.NotFound;
        }

        if (!warehouse.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var used = await db.StockMovements.AnyAsync(m => m.ShelfId == command.ShelfId, cancellationToken)
                   || await db.Materials.AnyAsync(m => m.Locations.Any(l => l.ShelfId == command.ShelfId && l.Quantity > 0), cancellationToken);
        if (used)
        {
            return WarehouseErrors.ShelfHasStock; // W4
        }

        var removed = warehouse.RemoveShelf(command.ShelfId);
        if (removed.IsFailure)
        {
            return removed.Error;
        }

        var designated = await db.Materials.Include(m => m.Locations)
            .Where(m => m.Locations.Any(l => l.ShelfId == command.ShelfId))
            .ToListAsync(cancellationToken);
        foreach (var material in designated)
        {
            material.RemoveEmptyLocation(warehouse.Id, command.ShelfId);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return warehouse.ToResponse();
    }
}
