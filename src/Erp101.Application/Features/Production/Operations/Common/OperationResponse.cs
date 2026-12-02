using System.Text.Json;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Common;

/// <summary>
/// One operation. <see cref="LotSize"/> is the project's production quantity × the component's quantity per end
/// product (R11). <see cref="Version"/> is sent as the ETag.
/// </summary>
public sealed record OperationResponse(
    Guid Id,
    Guid NodeId,
    int Sequence,
    string Name,
    string Description,
    OperationLocation Location,
    Guid? WorkstationId,
    Guid? DepartmentId,
    decimal CompanyHourlyRate,
    OperationCostMode CostMode,
    decimal LumpUnitCost,
    decimal MachineHourlyRate,
    decimal WorkerHourlyRate,
    Guid? GroupId,
    string Subcontractor,
    decimal ExternalUnitCost,
    DateOnly EarliestStart,
    DateOnly LatestFinish,
    decimal PlannedHours,
    decimal ActualHours,
    decimal SetupMinutes,
    decimal RunMinutesPerUnit,
    string Instructions,
    IReadOnlyList<OperationInputData> Inputs,
    IReadOnlyList<OperationConsumableData> Consumables,
    bool ConsumablesPosted,
    ProgressMode ProgressMode,
    decimal ProgressPercent,
    decimal CompletedQuantity,
    bool Completed,
    DateOnly? ActualFinish,
    bool OnTime,
    string DelayReason,
    QcStatus QcStatus,
    string QcNote,
    int? ReworkSequence,
    decimal LotSize,
    uint Version,
    IReadOnlyDictionary<string, JsonElement> CustomFields);
