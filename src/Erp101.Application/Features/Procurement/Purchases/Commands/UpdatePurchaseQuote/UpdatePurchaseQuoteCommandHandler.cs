using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.UpdatePurchaseQuote;

internal sealed class UpdatePurchaseQuoteCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<UpdatePurchaseQuoteCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(UpdatePurchaseQuoteCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(
            db, unitOfWork, time, command.Id, command.ExpectedVersion,
            (purchase, _) => ValueTask.FromResult<Result>(purchase.UpdateQuote(command.QuoteId, command.Quote.ToData())), cancellationToken);
}
