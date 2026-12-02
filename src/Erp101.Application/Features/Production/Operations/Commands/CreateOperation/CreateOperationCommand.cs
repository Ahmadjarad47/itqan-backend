using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Commands.CreateOperation;

/// <summary>
/// Adds an operation to a make component's route (R1). Every field is optional: what is missing takes the
/// front end's "new operation" values (R2 sequence last + 10, R6 dates after the last operation, 8 h, 15/30 min).
/// </summary>
public sealed record CreateOperationCommand(
    Guid NodeId,
    int? Sequence,
    string? Name,
    string? Description,
    OperationLocation? Location,
    Guid? WorkstationId,
    Guid? DepartmentId,
    decimal? CompanyHourlyRate,
    string? Subcontractor,
    decimal? ExternalUnitCost,
    DateOnly? EarliestStart,
    DateOnly? LatestFinish,
    decimal? PlannedHours,
    decimal? SetupMinutes,
    decimal? RunMinutesPerUnit,
    string? Instructions,
    IReadOnlyList<OperationInputData>? Inputs,
    OperationCostMode? CostMode = null,
    decimal? LumpUnitCost = null,
    decimal? MachineHourlyRate = null,
    decimal? WorkerHourlyRate = null) : ICommand<OperationResponse>;
