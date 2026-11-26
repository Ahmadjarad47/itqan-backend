using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.DeletePurchase;

internal sealed class DeletePurchaseCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeletePurchaseCommand>
{
    public async ValueTask<Result> Handle(DeletePurchaseCommand command, CancellationToken cancellationToken)
    {
        var purchase = await PurchaseLoader.LoadAsync(db, command.Id, forChange: true, cancellationToken);
        if (purchase is null)
        {
            return PurchaseErrors.NotFound;
        }

        if (!purchase.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var deletable = purchase.EnsureDeletable(); // R11
        if (deletable.IsFailure)
        {
            return deletable;
        }

        db.PurchaseRequests.Remove(purchase);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
