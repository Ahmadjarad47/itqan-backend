using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Commands.UpdateMaterial;

internal sealed class UpdateMaterialCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks)
    : ICommandHandler<UpdateMaterialCommand, MaterialResponse>
{
    // A transaction holding the card's lock: it reads the stock, like a movement does (StockLoader).
    public async ValueTask<Result<MaterialResponse>> Handle(UpdateMaterialCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<MaterialResponse>> RunAsync(UpdateMaterialCommand command, CancellationToken cancellationToken)
    {
        var (material, history) = await StockLoader.LoadAsync(db, locks, command.Id, cancellationToken);
        if (material is null)
        {
            return MaterialErrors.NotFound;
        }

        if (!material.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var code = command.Code.Trim().ToUpperInvariant();
        var check = await MaterialChecks.CanSaveAsync(db, code, command.CategoryId, command.NatureId, material.Id, cancellationToken);
        if (check.IsFailure)
        {
            return check.Error;
        }

        var methodChanged = material.CostMethod != command.CostMethod;
        material.Update(new MaterialCard(code, command.Name, command.Kind, command.Unit, command.MinStock, command.MaxStock, command.CategoryId,
            command.NatureId, command.CostMethod, command.MarginType, command.MarginValue, command.Notes));
        if (methodChanged)
        {
            StockPosting.Revalue(material, history); // S8
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return material.ToResponse(await PlaceNames.LoadAsync(db, cancellationToken));
    }
}
