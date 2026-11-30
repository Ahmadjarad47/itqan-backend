using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.AddPurchaseContact;

internal sealed class AddPurchaseContactCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, INumberSequence numbers, TimeProvider time)
    : ICommandHandler<AddPurchaseContactCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(AddPurchaseContactCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(db, unitOfWork, time, command.Id, command.ExpectedVersion, async (purchase, today) =>
        {
            var supplier = await PurchaseChecks.SupplierExistsAsync(locks, command.SupplierId, cancellationToken);
            if (supplier.IsFailure)
            {
                return supplier;
            }

            var number = await ProcurementNumbers.NextRfqAsync(numbers, today.Year, cancellationToken);
            return purchase.AddContact(number, command.SupplierId, command.ContactedAt, command.Channel, command.ExpectedReplyDate, command.Note ?? string.Empty);
        }, cancellationToken);
}
