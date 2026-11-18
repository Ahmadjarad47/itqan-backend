using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Commands.DeleteMaterial;

internal sealed class DeleteMaterialCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteMaterialCommand>
{
    public async ValueTask<Result> Handle(DeleteMaterialCommand command, CancellationToken cancellationToken)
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

        if (await db.StockMovements.AnyAsync(m => m.MaterialId == material.Id, cancellationToken))
        {
            return MaterialErrors.HasMovements; // M5
        }

        db.Materials.Remove(material);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
