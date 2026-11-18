using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Commands.UpdateOperation;

internal sealed class UpdateOperationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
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
            command.Instructions);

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
