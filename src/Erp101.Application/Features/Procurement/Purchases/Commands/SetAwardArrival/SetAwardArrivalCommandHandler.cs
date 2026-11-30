using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardArrival;

internal sealed class SetAwardArrivalCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<SetAwardArrivalCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(SetAwardArrivalCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(
            db, unitOfWork, time, command.Id, command.ExpectedVersion,
            (purchase, _) => ValueTask.FromResult(purchase.SetArrival(command.AwardId, command.Date, command.Note ?? string.Empty)), cancellationToken);
}
