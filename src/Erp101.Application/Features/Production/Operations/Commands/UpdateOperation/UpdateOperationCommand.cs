using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Commands.UpdateOperation;

/// <summary>The planning data, the inputs and the consumables (each list replaced as a whole). Progress, completion and quality have their own commands.</summary>
public sealed record UpdateOperationCommand(
    Guid Id,
    int Sequence,
    string Name,
    string Description,
    OperationLocation Location,
    Guid? WorkstationId,
    Guid? DepartmentId,
    decimal CompanyHourlyRate,
    string Subcontractor,
    decimal ExternalUnitCost,
    DateOnly EarliestStart,
    DateOnly LatestFinish,
    decimal PlannedHours,
    decimal SetupMinutes,
    decimal RunMinutesPerUnit,
    string Instructions,
    IReadOnlyList<OperationInputData> Inputs,
    IReadOnlyList<OperationConsumableData> Consumables,
    uint ExpectedVersion,
    OperationCostMode? CostMode = null,
    decimal? LumpUnitCost = null,
    decimal? MachineHourlyRate = null,
    decimal? WorkerHourlyRate = null) : ICommand<OperationResponse>;
