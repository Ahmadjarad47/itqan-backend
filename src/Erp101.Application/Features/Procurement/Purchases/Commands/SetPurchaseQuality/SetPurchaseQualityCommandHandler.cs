using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseQuality;

internal sealed class SetPurchaseQualityCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<SetPurchaseQualityCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(SetPurchaseQualityCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(
            db, unitOfWork, time, command.Id, command.ExpectedVersion,
            (purchase, _) => ValueTask.FromResult(purchase.SetQuality(command.Result, command.CorrectiveAction ?? string.Empty)), cancellationToken);
}
