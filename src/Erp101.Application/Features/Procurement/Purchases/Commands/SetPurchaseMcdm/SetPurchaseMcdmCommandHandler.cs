using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseMcdm;

internal sealed class SetPurchaseMcdmCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<SetPurchaseMcdmCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(SetPurchaseMcdmCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(
            db, unitOfWork, time, command.Id, command.ExpectedVersion,
            (purchase, _) => ValueTask.FromResult(purchase.SetMcdm(new McdmMatrix(command.Criteria, command.Scores))), cancellationToken);
}
