using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.AddPurchaseQuote;

internal sealed class AddPurchaseQuoteCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time)
    : ICommandHandler<AddPurchaseQuoteCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(AddPurchaseQuoteCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(db, unitOfWork, time, command.Id, command.ExpectedVersion, async (purchase, _) =>
        {
            var supplier = await PurchaseChecks.SupplierExistsAsync(locks, command.SupplierId, cancellationToken);
            return supplier.IsFailure ? supplier : purchase.AddQuote(command.SupplierId, command.Quote.ToData());
        }, cancellationToken);
}
