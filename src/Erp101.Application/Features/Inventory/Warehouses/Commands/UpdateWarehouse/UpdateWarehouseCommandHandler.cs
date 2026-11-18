using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.UpdateWarehouse;

internal sealed class UpdateWarehouseCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateWarehouseCommand, WarehouseResponse>
{
    public async ValueTask<Result<WarehouseResponse>> Handle(UpdateWarehouseCommand command, CancellationToken cancellationToken)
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

        var code = command.Code.Trim().ToUpperInvariant();
        var check = await WarehouseChecks.CanSaveAsync(db, code, command.ParentId, command.ManagerId, warehouse.Id, cancellationToken);
        if (check.IsFailure)
        {
            return check.Error;
        }

        warehouse.Update(code, command.Name, command.Address, command.Phones, command.ManagerId, command.ParentId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return warehouse.ToResponse();
    }
}
