using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardQuality;

internal sealed class SetAwardQualityCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<SetAwardQualityCommand, PurchaseResponse>
{
    public ValueTask<Result<PurchaseResponse>> Handle(SetAwardQualityCommand command, CancellationToken cancellationToken) =>
        PurchaseChange.ApplyAsync(
            db, unitOfWork, time, command.Id, command.ExpectedVersion,
            (purchase, today) => ValueTask.FromResult(
                purchase.SetAwardQuality(command.AwardId, command.Result, command.Date, command.Note ?? string.Empty, command.CorrectiveAction ?? string.Empty, today)), cancellationToken);
}
