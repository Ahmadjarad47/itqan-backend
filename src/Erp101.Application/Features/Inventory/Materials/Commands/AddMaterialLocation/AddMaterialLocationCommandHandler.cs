using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Commands.AddMaterialLocation;

internal sealed class AddMaterialLocationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<AddMaterialLocationCommand, MaterialResponse>
{
    public async ValueTask<Result<MaterialResponse>> Handle(AddMaterialLocationCommand command, CancellationToken cancellationToken)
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

        var place = await MaterialChecks.PlaceExistsAsync(db, command.WarehouseId, command.ShelfId, cancellationToken);
        if (place.IsFailure)
        {
            return place.Error;
        }

        material.DesignateLocation(command.WarehouseId, command.ShelfId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return material.ToResponse(await PlaceNames.LoadAsync(db, cancellationToken));
    }
}
