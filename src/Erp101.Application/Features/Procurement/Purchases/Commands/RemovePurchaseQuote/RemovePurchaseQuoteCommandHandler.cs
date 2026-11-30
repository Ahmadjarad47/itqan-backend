using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.RemovePurchaseQuote;

internal sealed class RemovePurchaseQuoteCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<RemovePurchaseQuoteCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(RemovePurchaseQuoteCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(db, unitOfWork, time, command.Id, command.ExpectedVersion, async (purchase, _) =>
        {
            var removed = purchase.RemoveQuote(command.QuoteId);
            if (removed.IsSuccess)
            {
                await AttachmentCleanup.RemoveForSubAsync(db, purchase.Id, [command.QuoteId], cancellationToken); // spec 11, T24
            }

            return removed;
        }, cancellationToken);
}
