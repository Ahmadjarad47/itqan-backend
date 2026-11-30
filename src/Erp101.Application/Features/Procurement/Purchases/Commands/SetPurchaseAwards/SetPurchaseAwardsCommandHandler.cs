using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseAwards;

internal sealed class SetPurchaseAwardsCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<SetPurchaseAwardsCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(SetPurchaseAwardsCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(db, unitOfWork, time, command.Id, command.ExpectedVersion, async (purchase, _) =>
        {
            var before = purchase.Awards.Select(a => a.Id).ToList();
            var changed = purchase.SetAwards(command.Awards);
            if (changed.IsSuccess)
            {
                var removed = before.Except(purchase.Awards.Select(a => a.Id)).ToList();
                await AttachmentCleanup.RemoveForSubAsync(db, purchase.Id, removed, cancellationToken); // T24
            }

            return changed;
        }, cancellationToken);
}
