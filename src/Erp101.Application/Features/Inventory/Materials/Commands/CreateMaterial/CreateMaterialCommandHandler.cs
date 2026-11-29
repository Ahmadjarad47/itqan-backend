using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Commands.CreateMaterial;

/// <summary>The card and its opening receipts are saved together: all or nothing.</summary>
internal sealed class CreateMaterialCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time)
    : ICommandHandler<CreateMaterialCommand, MaterialResponse>
{
    private const string OpeningReference = "رصيد افتتاحي";

    // One transaction: what is checked here stays true until the change is saved (see IDbLocks).
    public async ValueTask<Result<MaterialResponse>> Handle(CreateMaterialCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<MaterialResponse>> RunAsync(CreateMaterialCommand command, CancellationToken cancellationToken)
    {
        var code = string.IsNullOrWhiteSpace(command.Code)
            ? await MaterialChecks.SuggestCodeAsync(db, command.CategoryId, command.NatureId, cancellationToken)
            : command.Code.Trim().ToUpperInvariant();

        var check = await MaterialChecks.CanSaveAsync(db, code, command.CategoryId, command.NatureId, selfId: null, cancellationToken);
        if (check.IsFailure)
        {
            return check.Error;
        }

        var held = await WarehouseLocks.HoldAsync(
            locks, command.Opening.Select(o => o.WarehouseId).Concat(command.Storage.Select(s => s.WarehouseId)), cancellationToken);
        if (held.IsFailure)
        {
            return held.Error;
        }

        foreach (var (warehouseId, shelfId) in command.Opening.Select(o => (o.WarehouseId, o.ShelfId)).Concat(command.Storage.Select(s => (s.WarehouseId, s.ShelfId))))
        {
            var place = await MaterialChecks.PlaceExistsAsync(db, warehouseId, shelfId, cancellationToken);
            if (place.IsFailure)
            {
                return place.Error; // S3
            }
        }

        var material = Material.Create(
            new MaterialCard(code, command.Name, command.Kind, command.Unit, command.MinStock, command.MaxStock, command.CategoryId, command.NatureId,
                command.CostMethod, command.MarginType, command.MarginValue, command.Notes),
            command.UnitCost);
        foreach (var place in command.Storage)
        {
            material.DesignateLocation(place.WarehouseId, place.ShelfId);
        }

        var now = time.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var opening = command.Opening
            .Select(o => StockMovement.Receipt(
                material.Id, o.WarehouseId, o.ShelfId, o.Quantity, o.UnitCost, today, now, ReceiptSource.Opening, string.Empty, OpeningReference, o.ExpiryDate))
            .ToList();
        var posted = StockPosting.Post(material, [], opening, StockDates.LatestToday(time.GetUtcNow()));
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        db.Materials.Add(material);
        db.StockMovements.AddRange(opening);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return material.ToResponse(await PlaceNames.LoadAsync(db, cancellationToken));
    }
}
