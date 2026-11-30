using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.UpdatePurchase;

internal sealed class UpdatePurchaseCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time)
    : ICommandHandler<UpdatePurchaseCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(UpdatePurchaseCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(db, unitOfWork, time, command.Id, command.ExpectedVersion, async (purchase, _) =>
        {
            var warehouse = await PurchaseChecks.WarehouseExistsAsync(locks, command.WarehouseId, cancellationToken);
            return warehouse.IsFailure
                ? warehouse
                : purchase.Update(new PurchaseData(
                    command.Title, command.Quantity, command.Unit, command.Priority, command.WarehouseId, command.Eta, command.RevisedEta), command.EtaRevisionReason);
        }, cancellationToken);
}
