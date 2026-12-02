using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Production;

namespace Erp101.Api.Endpoints.Production.Operations.UpdateOperation;

/// <summary>The whole plan; <see cref="Inputs"/> replaces the existing inputs (send [] for none).</summary>
public sealed record UpdateOperationRequest(
    int Sequence,
    string Name,
    string? Description,
    OperationLocation Location,
    Guid? WorkstationId,
    Guid? DepartmentId,
    decimal CompanyHourlyRate,
    string? Subcontractor,
    decimal ExternalUnitCost,
    DateOnly EarliestStart,
    DateOnly LatestFinish,
    decimal PlannedHours,
    decimal SetupMinutes,
    decimal RunMinutesPerUnit,
    string? Instructions,
    IReadOnlyList<OperationInputData>? Inputs,
    IReadOnlyList<OperationConsumableData>? Consumables,
    OperationCostMode? CostMode = null,
    decimal? LumpUnitCost = null,
    decimal? MachineHourlyRate = null,
    decimal? WorkerHourlyRate = null);
