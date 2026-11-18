using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Commands.SetOperationCompletion;

/// <summary>
/// R7, and spec 05b P3–P5: the first completion takes the consumables from stock (quantity per unit × lot size, from
/// the fullest places first) as <c>consumption</c> movements, once in the operation's life. If one card is short,
/// nothing is saved (P4). Undoing the completion does not return them.
/// </summary>
internal sealed class SetOperationCompletionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<SetOperationCompletionCommand, OperationResponse>
{
    public async ValueTask<Result<OperationResponse>> Handle(SetOperationCompletionCommand command, CancellationToken cancellationToken)
    {
        var (operation, route) = await RouteLoader.ForOperationAsync(db, command.Id, forChange: true, cancellationToken);
        if (operation is null || route is null)
        {
            return OperationErrors.NotFound;
        }

        if (!operation.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var now = time.GetUtcNow();
        operation.SetCompleted(command.Completed, command.ActualFinish, DateOnly.FromDateTime(now.UtcDateTime));

        if (operation.Completed && !operation.ConsumablesPosted && operation.Consumables.Count > 0)
        {
            var posted = await ConsumeAsync(operation, route.LotSize, now, cancellationToken);
            if (posted.IsFailure)
            {
                return posted.Error; // P4: the operation stays not completed (nothing is saved)
            }

            operation.MarkConsumablesPosted();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return operation.ToResponse(route.LotSize);
    }

    private async Task<Result> ConsumeAsync(RoutingOperation operation, decimal lotSize, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var date = operation.ActualFinish ?? DateOnly.FromDateTime(now.UtcDateTime);
        var reference = $"عملية {operation.Sequence} - {operation.Name}";
        foreach (var consumable in operation.Consumables)
        {
            var (material, history) = await StockLoader.LoadAsync(db, consumable.MaterialId, cancellationToken);
            if (material is null)
            {
                return MaterialErrors.NotFound;
            }

            var needed = consumable.Quantity * lotSize;
            if (material.PlanDeduction(needed) is not { } legs)
            {
                return StockErrors.InsufficientFor(material.Name, material.Stock, needed);
            }

            var movements = legs
                .Select(leg => StockMovement.Consumption(material.Id, operation.Id, leg.WarehouseId, leg.ShelfId, leg.Quantity, date, now, reference))
                .ToList();
            var posted = StockPosting.Post(material, history, movements);
            if (posted.IsFailure)
            {
                return posted.Error;
            }

            db.StockMovements.AddRange(movements);
        }

        return Result.Success();
    }
}
