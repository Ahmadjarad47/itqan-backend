using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Commands.StartProductionOrder;

internal sealed class StartProductionOrderCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks)
    : ICommandHandler<StartProductionOrderCommand, ProductionOrderResponse>
{
    public async ValueTask<Result<ProductionOrderResponse>> Handle(StartProductionOrderCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<ProductionOrderResponse>> RunAsync(StartProductionOrderCommand command, CancellationToken cancellationToken)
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

        if (order.Status != ProductionOrderStatus.Reserved)
        {
            return ProductionOrderErrors.InvalidStatus; // C25: once
        }

        var missing = order.Reservations.Where(r => r.Missing > 0).ToList();
        if (missing.Count > 0 && !command.AcknowledgeShortage)
        {
            var ids = missing.Select(r => r.MaterialId).ToList();
            var names = await db.Materials.AsNoTracking().Where(m => ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Code, cancellationToken);
            return ProductionOrderErrors.ShortageNotAcknowledged(string.Join("، ", missing.Select(r => $"{names.GetValueOrDefault(r.MaterialId)} ({r.Missing:0.####})")));
        }

        // Serial numbers run across the project (C15): the named lock first, then the model.
        await locks.LockAsync(SerialNumbers.Lock, order.ProjectId, cancellationToken);
        var model = await db.ProjectModels.Include(m => m.Units).SingleAsync(m => m.Id == order.ModelId, cancellationToken);
        var projectCode = await db.Projects.Where(p => p.Id == order.ProjectId).Select(p => p.Code).SingleAsync(cancellationToken);
        var highest = await SerialNumbers.HighestAsync(db, order.ProjectId, cancellationToken);
        var units = model.AddUnits(order.Quantity, projectCode, highest, SerialUnitStatus.InProduction, order.Id);
        if (units.IsFailure)
        {
            return units.Error;
        }

        order.MarkStarted();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await ProductionOrderViews.ToResponseAsync(db, order, unchecked_: null, [.. units.Value.Select(u => u.Serial)], cancellationToken);
    }
}
