using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardOrder;

internal sealed class SetAwardOrderCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, INumberSequence numbers, TimeProvider time)
    : ICommandHandler<SetAwardOrderCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(SetAwardOrderCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(db, unitOfWork, time, command.Id, command.ExpectedVersion, async (purchase, today) =>
        {
            var award = purchase.Awards.SingleOrDefault(a => a.Id == command.AwardId);
            if (award is null)
            {
                return PurchaseErrors.AwardNotFound;
            }

            // A failed change rolls the transaction back, so a number taken for it is not lost.
            var number = award.PoNumber ?? await ProcurementNumbers.NextOrderAsync(numbers, today.Year, cancellationToken);
            return purchase.SetOrder(command.AwardId, number, command.Date, command.Note ?? string.Empty);
        }, cancellationToken);
}
