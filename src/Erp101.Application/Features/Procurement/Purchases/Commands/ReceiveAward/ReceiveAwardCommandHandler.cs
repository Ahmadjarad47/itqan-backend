using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.ReceiveAward;

internal sealed class ReceiveAwardCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time)
    : ICommandHandler<ReceiveAwardCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(ReceiveAwardCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(db, unitOfWork, time, command.Id, command.ExpectedVersion, async (purchase, today) =>
        {
            var received = purchase.Receive(command.AwardId, command.Date ?? today);
            return received.IsFailure
                ? received.Error
                : await PurchaseReceiving.ReceiveAsync(db, locks, purchase, received.Value, time.GetUtcNow(), cancellationToken);
        }, cancellationToken);
}
