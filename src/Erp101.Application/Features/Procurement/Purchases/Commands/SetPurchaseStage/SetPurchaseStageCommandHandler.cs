using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseStage;

internal sealed class SetPurchaseStageCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time)
    : ICommandHandler<SetPurchaseStageCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(SetPurchaseStageCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(db, unitOfWork, time, command.Id, command.ExpectedVersion, async (purchase, today) =>
        {
            var changed = purchase.SetStage(command.Key, command.Done, command.Date, command.StartDate, command.Note, today);
            if (changed.IsFailure || command.Key != PurchaseStageKey.WarehouseReceipt || !command.Done)
            {
                return changed;
            }

            return await PurchaseReceiving.ReceiveAsync(db, locks, purchase, today, time.GetUtcNow(), cancellationToken); // R9
        }, cancellationToken);
}
