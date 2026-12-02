using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Commands.CreateOperation;

internal sealed class CreateOperationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<CreateOperationCommand, OperationResponse>
{
    private const string DefaultName = "عملية جديدة";

    public async ValueTask<Result<OperationResponse>> Handle(CreateOperationCommand command, CancellationToken cancellationToken)
    {
        var route = await RouteLoader.ForNodeAsync(db, command.NodeId, forChange: false, cancellationToken);
        if (route is null)
        {
            return BomNodeErrors.NotFound;
        }

        if (route.Node.Decision != SourcingDecision.Make)
        {
            return OperationErrors.NotMakeComponent; // R1
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var (defaultStart, _) = Routing.DefaultWindow(route.Route, today);
        var start = command.EarliestStart ?? defaultStart;
        var location = command.Location ?? OperationLocation.Internal;
        var onFloor = location == OperationLocation.Internal;
        var mode = onFloor ? command.CostMode ?? OperationCostMode.Hourly : OperationCostMode.Hourly;
        if (mode == OperationCostMode.Lump && command.LumpUnitCost is null)
        {
            return OperationErrors.LumpCostRequired; // L7b
        }

        var machineRate = await OperationRates.MachineRateAsync(db, location, command.WorkstationId, command.MachineHourlyRate, current: null, today, cancellationToken);
        var plan = new OperationPlan(
            command.Sequence ?? Routing.NextSequence(route.Route),
            string.IsNullOrWhiteSpace(command.Name) ? DefaultName : command.Name,
            command.Description ?? string.Empty,
            location,
            command.WorkstationId,
            command.DepartmentId,
            command.CompanyHourlyRate ?? 0,
            command.Subcontractor ?? string.Empty,
            command.ExternalUnitCost ?? 0,
            start,
            command.LatestFinish ?? start.AddDays(2),
            command.PlannedHours ?? 8,
            command.SetupMinutes ?? 15,
            command.RunMinutesPerUnit ?? 30,
            command.Instructions ?? string.Empty,
            mode,
            mode == OperationCostMode.Lump ? command.LumpUnitCost ?? 0 : 0,
            machineRate,
            onFloor ? command.WorkerHourlyRate ?? 0 : 0);
        var inputs = command.Inputs ?? [];

        var check = await OperationChecks.CanSaveAsync(db, route, plan, inputs, selfId: null, cancellationToken);
        if (check.IsFailure)
        {
            return check.Error;
        }

        var operation = RoutingOperation.Create(route.Node.Id, plan);
        if (Erp101.Domain.Production.OperationGroups.FirstBroken([.. route.Route, operation]) is not null)
        {
            return OperationGroupErrors.WouldBreak; // L12: put in the middle of a group
        }

        operation.SetInputs(inputs.Select(i => (i.Kind, i.RefId, i.Quantity)));
        db.Operations.Add(operation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return operation.ToResponse(route.LotSize);
    }
}
