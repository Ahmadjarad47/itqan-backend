using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.DeleteWarehouse;

internal sealed class DeleteWarehouseCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteWarehouseCommand>
{
    public async ValueTask<Result> Handle(DeleteWarehouseCommand command, CancellationToken cancellationToken)
    {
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
