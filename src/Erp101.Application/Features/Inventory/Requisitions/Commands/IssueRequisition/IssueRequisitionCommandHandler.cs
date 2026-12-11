using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;
using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.IssueRequisition;

internal sealed class IssueRequisitionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time)
    : ICommandHandler<IssueRequisitionCommand, RequisitionResponse>
{
    // One transaction holding the locks of every card issued (in id order, so two issues over the same cards cannot deadlock).
    public async ValueTask<Result<RequisitionResponse>> Handle(IssueRequisitionCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<RequisitionResponse>> RunAsync(IssueRequisitionCommand command, CancellationToken cancellationToken)
    {
        var requisition = await db.Requisitions.Include(r => r.Lines).SingleOrDefaultAsync(r => r.Id == command.Id, cancellationToken);
        if (requisition is null)
        {
            return RequisitionErrors.NotFound;
        }

        var issued = command.Lines.Where(l => l.Quantity > 0).Select(l => l.LineId).ToHashSet();
        await StockLoader.LockAllAsync(locks, requisition.Lines.Where(l => issued.Contains(l.Id)).Select(l => l.MaterialId), cancellationToken);

        if (!requisition.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        if (!requisition.IsOpen)
        {
            return RequisitionErrors.Closed; // Q4
        }

        var now = time.GetUtcNow();
        var cards = new Dictionary<Guid, (Material Material, List<StockMovement> History, List<StockMovement> Issues)>();
        foreach (var issue in command.Lines.Where(l => l.Quantity > 0))
        {
            var line = requisition.Lines.FirstOrDefault(l => l.Id == issue.LineId);
            if (line is null)
            {
                return RequisitionErrors.LineNotFound;
            }

            if (issue.Quantity > line.Quantity)
            {
                return RequisitionErrors.OverRequested; // Q6
            }

            var place = await MaterialChecks.PlaceExistsAsync(db, issue.WarehouseId, issue.ShelfId, cancellationToken);
            if (place.IsFailure)
            {
                return place.Error;
            }

            if (!cards.TryGetValue(line.MaterialId, out var card))
            {
                var (material, history) = await StockLoader.LoadAsync(db, locks, line.MaterialId, cancellationToken);
                if (material is null)
                {
                    return RequisitionErrors.MaterialNotFound;
                }

                card = (material, history.ToList(), []);
                cards[line.MaterialId] = card;
            }

            // Nothing is posted yet, so what earlier lines take from the same place is subtracted here.
            var available = card.Material.QuantityAt(issue.WarehouseId, issue.ShelfId)
                + card.Issues.Where(m => m.WarehouseId == issue.WarehouseId && m.ShelfId == issue.ShelfId).Sum(m => m.Quantity);
            if (available < issue.Quantity)
            {
                return StockErrors.InsufficientFor(card.Material.Name, available, issue.Quantity); // Q6, S2: nothing is saved
            }

            var movement = StockMovement.Outgoing(
                card.Material.Id, StockMovementType.Issue, issue.WarehouseId, issue.ShelfId, issue.Quantity, command.Date, now,
                requisition.Number, $"طلب احتياج {requisition.Number}", issue.SellPrice, requisition.Id); // Q7
            card.Issues.Add(movement);
        }

        foreach (var (material, history, issues) in cards.Values)
        {
            // Spec 13, C24: a requisition of a project takes first from the stock held for that project's orders.
            var held = await OrderConsumption.TakeAsync(db, material.Id, -issues.Sum(m => m.Quantity), orderId: null, requisition.ProjectId, cancellationToken);
            var posted = StockPosting.Post(material, history, issues, StockDates.LatestToday(now), held.Value);
            if (posted.IsFailure)
            {
                return posted.Error;
            }

            material.AddReserved(-held.Value);

            db.StockMovements.AddRange(issues);
        }

        requisition.MarkDelivered(command.Date);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await RequisitionView.BuildAsync(db, requisition, DateOnly.FromDateTime(now.UtcDateTime), cancellationToken);
    }
}
