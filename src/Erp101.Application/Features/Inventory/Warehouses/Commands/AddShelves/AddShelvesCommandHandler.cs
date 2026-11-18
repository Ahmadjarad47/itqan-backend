using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.AddShelves;

internal sealed class AddShelvesCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<AddShelvesCommand, WarehouseResponse>
{
    public async ValueTask<Result<WarehouseResponse>> Handle(AddShelvesCommand command, CancellationToken cancellationToken)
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

        Result added = string.IsNullOrWhiteSpace(command.Prefix)
            ? warehouse.AddShelf(command.Code!, command.Name ?? string.Empty)
            : warehouse.AddShelfRange(command.Prefix, command.Count!.Value);
        if (added.IsFailure)
        {
            return added.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return warehouse.ToResponse();
    }
}
