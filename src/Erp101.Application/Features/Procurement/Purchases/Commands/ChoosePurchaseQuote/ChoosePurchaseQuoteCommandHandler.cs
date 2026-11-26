using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.ChoosePurchaseQuote;

internal sealed class ChoosePurchaseQuoteCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<ChoosePurchaseQuoteCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(ChoosePurchaseQuoteCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(
            db, unitOfWork, time, command.Id, command.ExpectedVersion, (purchase, _) => ValueTask.FromResult(purchase.ChooseQuote(command.QuoteId)), cancellationToken);
}
