using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.UpdatePurchaseContact;

internal sealed class UpdatePurchaseContactCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<UpdatePurchaseContactCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(UpdatePurchaseContactCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(db, unitOfWork, time, command.Id, command.ExpectedVersion, (purchase, _) =>
        {
            var updated = purchase.UpdateContact(
                command.ContactId, command.ContactedAt, command.Channel, command.ExpectedReplyDate, command.Note ?? string.Empty, command.Replied);
            return ValueTask.FromResult<Result>(updated);
        }, cancellationToken);
}
