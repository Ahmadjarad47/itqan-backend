using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.CreateWarehouse;

internal sealed class CreateWarehouseCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateWarehouseCommand, WarehouseResponse>
{
    public async ValueTask<Result<WarehouseResponse>> Handle(CreateWarehouseCommand command, CancellationToken cancellationToken)
    {
        var code = command.Code.Trim().ToUpperInvariant();
        var check = await WarehouseChecks.CanSaveAsync(db, code, command.ParentId, command.ManagerId, selfId: null, cancellationToken);
        if (check.IsFailure)
        {
            return check.Error;
        }

        var warehouse = Warehouse.Create(code, command.Name, command.Address, command.Phones, command.ManagerId, command.ParentId);
        db.Warehouses.Add(warehouse);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return warehouse.ToResponse();
    }
}
