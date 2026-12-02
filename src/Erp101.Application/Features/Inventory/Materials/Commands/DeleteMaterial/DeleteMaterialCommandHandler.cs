using Erp101.Domain.Procurement;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Files;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Commands.DeleteMaterial;

internal sealed class DeleteMaterialCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks) : ICommandHandler<DeleteMaterialCommand>
{
    // One transaction: what is checked here stays true until the change is saved (see IDbLocks).
    public async ValueTask<Result> Handle(DeleteMaterialCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result> RunAsync(DeleteMaterialCommand command, CancellationToken cancellationToken)
    {
        await locks.LockRowAsync<Material>(command.Id, RowLock.Update, cancellationToken); // waits for anything adding a use of it

        var material = await db.Materials.Include(m => m.Locations).SingleOrDefaultAsync(m => m.Id == command.Id, cancellationToken);
        if (material is null)
        {
            return MaterialErrors.NotFound;
        }

        if (!material.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        if (material.Reserved > 0 || await db.ProductionOrders.AnyAsync(
                o => o.Status != ProductionOrderStatus.Cancelled && o.Reservations.Any(r => r.MaterialId == material.Id), cancellationToken))
        {
            return MaterialErrors.Reserved; // spec 13, C27
        }

        if (await db.StockMovements.AnyAsync(m => m.MaterialId == material.Id, cancellationToken))
        {
            return MaterialErrors.HasMovements; // M5
        }

        var used = await db.Operations.AnyAsync(o => o.Consumables.Any(c => c.MaterialId == material.Id)
                                                     || o.Inputs.Any(i => i.Kind == OperationInputKind.Material && i.RefId == material.Id), cancellationToken)
                   || await db.BomNodes.AnyAsync(n => n.Materials.Any(m => m.MaterialId == material.Id), cancellationToken)
                   || await db.Requisitions.AnyAsync(r => r.Lines.Any(l => l.MaterialId == material.Id), cancellationToken);
        if (used)
        {
            return MaterialErrors.InUse; // spec 05b, P7
        }

        if (await db.PurchaseRequests.AnyAsync(
                r => r.MaterialId == material.Id && !r.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done), cancellationToken))
        {
            return MaterialErrors.InUseByPurchase; // its receipt would have nowhere to go
        }

        await AttachmentCleanup.RemoveForAsync(db, AttachmentOwnerType.Material, [material.Id], cancellationToken); // spec 09, A4
        db.Materials.Remove(material);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
