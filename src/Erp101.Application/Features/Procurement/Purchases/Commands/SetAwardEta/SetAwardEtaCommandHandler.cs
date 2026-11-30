using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardEta;

internal sealed class SetAwardEtaCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<SetAwardEtaCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(SetAwardEtaCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(
            db, unitOfWork, time, command.Id, command.ExpectedVersion,
            (purchase, _) => ValueTask.FromResult(purchase.SetAwardEta(command.AwardId, command.Eta, command.RevisedEta, command.Reason)), cancellationToken);
}
