using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseStage;

internal sealed class SetPurchaseStageCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, INumberSequence numbers, TimeProvider time)
    : ICommandHandler<SetPurchaseStageCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(SetPurchaseStageCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(db, unitOfWork, time, command.Id, command.ExpectedVersion, async (purchase, today) =>
        {
            var changed = purchase.SetStage(command.Key, command.Done, command.Date, command.StartDate, command.Note, today, command.Skip);
            if (changed.IsFailure || command is not { Key: PurchaseStageKey.PoCreated, Done: true, Skip: false })
            {
                return changed;
            }

            // T15: completing the stage issues the orders still missing, dated like the stage.
            var date = purchase.Stage(PurchaseStageKey.PoCreated).Date ?? today;
            foreach (var award in purchase.Awards.Where(a => a.PoNumber is null && a.ReceivedOn is null).OrderBy(a => a.Id).ToList())
            {
                var number = await ProcurementNumbers.NextOrderAsync(numbers, today.Year, cancellationToken);
                var ordered = purchase.SetOrder(award.Id, number, date, string.Empty);
                if (ordered.IsFailure)
                {
                    return ordered;
                }
            }

            return changed;
        }, cancellationToken);
}
