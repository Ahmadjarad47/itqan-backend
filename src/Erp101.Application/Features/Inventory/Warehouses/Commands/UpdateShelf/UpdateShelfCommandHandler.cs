using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.UpdateShelf;

internal sealed class UpdateShelfCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateShelfCommand, WarehouseResponse>
{
    public async ValueTask<Result<WarehouseResponse>> Handle(UpdateShelfCommand command, CancellationToken cancellationToken)
    {
        var warehouse = await db.Warehouses.Include(w => w.Shelves).SingleOrDefaultAsync(w => w.Id == command.WarehouseId, cancellationToken);
        if (warehouse is null)
        {
            return WarehouseErrors.NotFound;
        }

        if (!warehouse.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var updated = warehouse.UpdateShelf(command.ShelfId, command.Code, command.Name);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return warehouse.ToResponse();
    }
}
