using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Commands.ReserveProductionOrder;

internal sealed class ReserveProductionOrderCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks)
    : ICommandHandler<ReserveProductionOrderCommand, ProductionOrderResponse>
{
    public async ValueTask<Result<ProductionOrderResponse>> Handle(ReserveProductionOrderCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<ProductionOrderResponse>> RunAsync(ReserveProductionOrderCommand command, CancellationToken cancellationToken)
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

        if (!order.IsActive)
        {
            return ProductionOrderErrors.InvalidStatus;
        }

        var cards = await OrderCards.LockAsync(db, locks, order.Reservations.Where(r => r.Missing > 0).Select(r => r.MaterialId), cancellationToken);
        foreach (var card in cards.Values)
        {
            card.AddReserved(order.Reserve(card.Id, card.Available));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await ProductionOrderViews.ToResponseAsync(db, order, unchecked_: null, serials: null, cancellationToken);
    }
}
