using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Commands.CancelProductionOrder;

internal sealed class CancelProductionOrderCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks)
    : ICommandHandler<CancelProductionOrderCommand, ProductionOrderResponse>
{
    public async ValueTask<Result<ProductionOrderResponse>> Handle(CancelProductionOrderCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<ProductionOrderResponse>> RunAsync(CancelProductionOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await ProductionOrderViews.LoadAsync(db, command.Id, forChange: true, cancellationToken);
        if (order is null)
        {
            return ProductionOrderErrors.NotFound;
        }

        if (!order.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var cards = await OrderCards.LockAsync(db, locks, order.Reservations.Select(r => r.MaterialId), cancellationToken);
        var released = order.Cancel();
        if (released.IsFailure)
        {
            return released.Error;
        }

        foreach (var (materialId, amount) in released.Value)
        {
            cards[materialId].AddReserved(-amount);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await ProductionOrderViews.ToResponseAsync(db, order, unchecked_: null, serials: null, cancellationToken);
    }
}
