using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.IssueRequisition;

internal sealed class IssueRequisitionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<IssueRequisitionCommand, RequisitionResponse>
{
    public async ValueTask<Result<RequisitionResponse>> Handle(IssueRequisitionCommand command, CancellationToken cancellationToken)
    {
        var requisition = await db.Requisitions.Include(r => r.Lines).SingleOrDefaultAsync(r => r.Id == command.Id, cancellationToken);
        if (requisition is null)
        {
            return RequisitionErrors.NotFound;
        }

        if (!requisition.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        if (!requisition.IsOpen)
        {
            return RequisitionErrors.Closed; // Q4
        }

        var now = time.GetUtcNow();
        var cards = new Dictionary<Guid, (Material Material, List<StockMovement> History)>();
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
                var (material, history) = await StockLoader.LoadAsync(db, line.MaterialId, cancellationToken);
                card = (material!, history.ToList());
                cards[line.MaterialId] = card;
            }

            var available = card.Material.QuantityAt(issue.WarehouseId, issue.ShelfId);
            if (available < issue.Quantity)
            {
                return StockErrors.InsufficientFor(card.Material.Name, available, issue.Quantity); // Q6, S2: nothing is saved
            }

            var movement = StockMovement.Outgoing(
                card.Material.Id, StockMovementType.Issue, issue.WarehouseId, issue.ShelfId, issue.Quantity, command.Date, now,
                requisition.Number, $"طلب احتياج {requisition.Number}", issue.SellPrice, requisition.Id); // Q7
            var posted = StockPosting.Post(card.Material, card.History, [movement], StockDates.LatestToday(time.GetUtcNow()));
            if (posted.IsFailure)
            {
                return posted.Error;
            }

            card.History.Add(movement);
            db.StockMovements.Add(movement);
        }

        requisition.MarkDelivered(command.Date);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await RequisitionView.BuildAsync(db, requisition, DateOnly.FromDateTime(now.UtcDateTime), cancellationToken);
    }
}
