using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Commands.RemoveMaterialLocation;

internal sealed class RemoveMaterialLocationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<RemoveMaterialLocationCommand, MaterialResponse>
{
    public async ValueTask<Result<MaterialResponse>> Handle(RemoveMaterialLocationCommand command, CancellationToken cancellationToken)
    {
        var material = await db.Materials.Include(m => m.Locations).SingleOrDefaultAsync(m => m.Id == command.Id, cancellationToken);
        if (material is null)
        {
            return MaterialErrors.NotFound;
        }

        if (!material.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var removed = material.RemoveEmptyLocation(command.WarehouseId, command.ShelfId);
        if (removed.IsFailure)
        {
            return removed.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return material.ToResponse(await PlaceNames.LoadAsync(db, cancellationToken));
    }
}
