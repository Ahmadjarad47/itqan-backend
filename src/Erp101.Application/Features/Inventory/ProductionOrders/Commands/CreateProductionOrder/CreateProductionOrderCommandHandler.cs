using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Commands.CreateProductionOrder;

internal sealed class CreateProductionOrderCommandHandler(
    IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, INumberSequence sequence, TimeProvider time)
    : ICommandHandler<CreateProductionOrderCommand, ProductionOrderResponse>
{
    // One transaction: the cards are locked while their free stock is read and held (C19), so two orders never hold the same stock.
    public async ValueTask<Result<ProductionOrderResponse>> Handle(CreateProductionOrderCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<ProductionOrderResponse>> RunAsync(CreateProductionOrderCommand command, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().Where(p => p.Id == command.ProjectId).Select(p => new { p.Code, p.Kind }).SingleOrDefaultAsync(cancellationToken);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        if (project.Kind != ProjectKind.Production)
        {
            return ProjectErrors.ContractOnTemplate; // spec 19, T9
        }

        var versioning = await ProjectVersioning.LoadAsync(db, command.ProjectId, cancellationToken);
        var resolution = ConfigurationResolver.Resolve(
            [.. versioning.Nodes.Values],
            versioning.Versions,
            versioning.Impacts,
            [.. versioning.Links.Select(l => (l.InfluencerVersionId, l.AffectedVersionId))],
            command.Selections.ToDictionary(s => s.NodeId, s => s.VersionId));
        if (!resolution.Complete)
        {
            var clashes = resolution.Components.Where(c => c.Status is ResolutionStatus.Invalid or ResolutionStatus.Conflict).ToList();
            return clashes.Count > 0
                ? ProductionOrderErrors.Incompatible(string.Join("، ", clashes.Select(c => versioning.Nodes[c.NodeId].Code)))
                : ProductionOrderErrors.ConfigurationIncomplete; // C12
        }

        var selections = resolution.Selections;
        var frozen = ConfigurationFreezer.Describe(versioning, selections);
        var key = ConfigurationFreezer.KeyOf(frozen);
        var model = await db.ProjectModels.SingleOrDefaultAsync(m => m.ProjectId == command.ProjectId && m.ConfigurationKey == key, cancellationToken);
        if (model is null)
        {
            var taken = await db.ProjectModels.IgnoreQueryFilters().Where(m => m.ProjectId == command.ProjectId).CountAsync(cancellationToken);
            var code = ProjectModel.SuggestCode(project.Code, taken);
            while (await db.ProjectModels.AnyAsync(m => m.Code == code, cancellationToken))
            {
                code = ProjectModel.SuggestCode(project.Code, ++taken);
            }

            model = ProjectModel.Create(command.ProjectId, code, string.IsNullOrWhiteSpace(command.ModelName) ? $"تهيئة {code}" : command.ModelName, string.Empty);
            model.Freeze(key, ConfigurationFreezer.ItemsOf(model.Id, frozen));
            db.ProjectModels.Add(model);
        }

        var now = time.GetUtcNow();
        var plan = await RequirementPlanner.PlanAsync(db, versioning, selections, command.Quantity, cancellationToken);
        var ids = plan.Needs.Select(n => n.MaterialId).Order().ToList();
        foreach (var id in ids)
        {
            await locks.LockRowAsync<Material>(id, RowLock.Update, cancellationToken);
        }

        var cards = await db.Materials.Include(m => m.Locations).Where(m => ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id, cancellationToken);
        var number = await ProductionOrderNumbers.NextAsync(sequence, now.Year, cancellationToken);
        var order = ProductionOrder.Create(number, command.ProjectId, model.Id, command.Quantity, command.ContractRef, command.ContractDate);
        foreach (var need in plan.Needs.Where(n => cards.ContainsKey(n.MaterialId)))
        {
            var card = cards[need.MaterialId];
            order.Require(card.Id, need.Required);
            card.AddReserved(order.Reserve(card.Id, card.Available)); // C19: what the card has free, never more than it needs
        }

        db.ProductionOrders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await ProductionOrderViews.ToResponseAsync(db, order, plan.Unchecked, serials: null, cancellationToken);
    }
}
