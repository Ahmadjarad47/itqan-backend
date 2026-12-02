using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Common;

internal static class OperationMapping
{
    public static OperationResponse ToResponse(this RoutingOperation o, decimal lotSize) => new(
        o.Id,
        o.NodeId,
        o.Sequence,
        o.Name,
        o.Description,
        o.Location,
        o.WorkstationId,
        o.DepartmentId,
        o.CompanyHourlyRate,
        o.CostMode,
        o.LumpUnitCost,
        o.MachineHourlyRate,
        o.WorkerHourlyRate,
        o.GroupId,
        o.Subcontractor,
        o.ExternalUnitCost,
        o.EarliestStart,
        o.LatestFinish,
        o.PlannedHours,
        o.ActualHours,
        o.SetupMinutes,
        o.RunMinutesPerUnit,
        o.Instructions,
        [.. o.Inputs.Select(i => new OperationInputData(i.Kind, i.RefId, i.Quantity))],
        [.. o.Consumables.Select(c => new OperationConsumableData(c.MaterialId, c.Quantity))],
        o.ConsumablesPosted,
        o.ProgressMode,
        o.ProgressPercent,
        o.CompletedQuantity,
        o.Completed,
        o.ActualFinish,
        o.OnTime,
        o.DelayReason,
        o.QcStatus,
        o.QcNote,
        o.ReworkSequence,
        lotSize,
        o.Version,
        o.CustomFields);
}
