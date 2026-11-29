using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.CreatePurchase;

internal sealed class CreatePurchaseCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time)
    : ICommandHandler<CreatePurchaseCommand, PurchaseResponse>
{
    // One transaction: what is checked here stays true until the change is saved (see IDbLocks).
    public async ValueTask<Result<PurchaseResponse>> Handle(CreatePurchaseCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<PurchaseResponse>> RunAsync(CreatePurchaseCommand command, CancellationToken cancellationToken)
    {
        var material = await PurchaseChecks.MaterialExistsAsync(locks, command.MaterialId, cancellationToken);
        if (material.IsFailure)
        {
            return material.Error;
        }

        var warehouse = await PurchaseChecks.WarehouseExistsAsync(locks, command.WarehouseId, cancellationToken);
        if (warehouse.IsFailure)
        {
            return warehouse.Error;
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var number = await PurchaseChecks.NextNumberAsync(db, today.Year, cancellationToken);
        var purchase = PurchaseRequest.Open(
            number, null, null, command.MaterialId,
            new PurchaseData(command.Title, command.Quantity, command.Unit, command.Priority, command.WarehouseId, null, null));
        db.PurchaseRequests.Add(purchase);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await PurchaseView.BuildAsync(db, purchase, today, cancellationToken);
    }
}
