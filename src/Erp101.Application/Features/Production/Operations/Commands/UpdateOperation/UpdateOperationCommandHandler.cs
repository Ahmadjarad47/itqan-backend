using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Commands.UpdateOperation;

internal sealed class UpdateOperationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<UpdateOperationCommand, OperationResponse>
{
    public async ValueTask<Result<OperationResponse>> Handle(UpdateOperationCommand command, CancellationToken cancellationToken)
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

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var onFloor = command.Location == OperationLocation.Internal;
        var mode = onFloor ? command.CostMode ?? operation.CostMode : OperationCostMode.Hourly;
        if (mode == OperationCostMode.Lump && command.LumpUnitCost is null && operation.CostMode != OperationCostMode.Lump)
        {
            return OperationErrors.LumpCostRequired; // L7b
        }

        var machineRate = await OperationRates.MachineRateAsync(db, command.Location, command.WorkstationId, command.MachineHourlyRate, operation, today, cancellationToken);
        var plan = new OperationPlan(
            command.Sequence,
            command.Name,
            command.Description,
            command.Location,
            command.WorkstationId,
            command.DepartmentId,
            command.CompanyHourlyRate,
            command.Subcontractor,
            command.ExternalUnitCost,
            command.EarliestStart,
            command.LatestFinish,
            command.PlannedHours,
            command.SetupMinutes,
            command.RunMinutesPerUnit,
            command.Instructions,
            mode,
            mode == OperationCostMode.Lump ? command.LumpUnitCost ?? operation.LumpUnitCost : 0,
            machineRate,
            onFloor ? command.WorkerHourlyRate ?? operation.WorkerHourlyRate : 0);

        var check = await OperationChecks.CanSaveAsync(db, route, plan, command.Inputs, operation.Id, cancellationToken);
        if (check.IsFailure)
        {
            return check.Error;
        }

        var consumables = await OperationChecks.ConsumablesAllowedAsync(db, command.Consumables, cancellationToken);
        if (consumables.IsFailure)
        {
            return consumables.Error;
        }

        operation.UpdatePlan(plan);
        if (Erp101.Domain.Production.OperationGroups.FirstBroken(route.Route) is not null)
        {
            return OperationGroupErrors.WouldBreak; // L12: nothing is saved, the tracked change is dropped with the request
        }

        if (!SameInputs(operation, command.Inputs))
        {
            operation.SetInputs(command.Inputs.Select(i => (i.Kind, i.RefId, i.Quantity)));
        }

        if (!operation.Consumables.Select(c => (c.MaterialId, c.Quantity)).SequenceEqual(command.Consumables.Select(c => (c.MaterialId, c.Quantity))))
        {
            operation.SetConsumables(command.Consumables.Select(c => (c.MaterialId, c.Quantity)));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return operation.ToResponse(route.LotSize);
    }

    /// <summary>Unchanged inputs are left alone, so saving the same plan twice does not change the version.</summary>
    private static bool SameInputs(RoutingOperation operation, IReadOnlyList<OperationInputData> inputs) =>
        operation.Inputs.Select(i => (i.Kind, i.RefId, i.Quantity)).SequenceEqual(inputs.Select(i => (i.Kind, i.RefId, i.Quantity)));
}
