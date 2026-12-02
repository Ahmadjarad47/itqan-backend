using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Production;

namespace Erp101.Api.Endpoints.Production.Operations.CreateOperation;

/// <summary>Every field is optional; the body itself may be empty.</summary>
public sealed record CreateOperationRequest(
    int? Sequence = null,
    string? Name = null,
    string? Description = null,
    OperationLocation? Location = null,
    Guid? WorkstationId = null,
    Guid? DepartmentId = null,
    decimal? CompanyHourlyRate = null,
    string? Subcontractor = null,
    decimal? ExternalUnitCost = null,
    DateOnly? EarliestStart = null,
    DateOnly? LatestFinish = null,
    decimal? PlannedHours = null,
    decimal? SetupMinutes = null,
    decimal? RunMinutesPerUnit = null,
    string? Instructions = null,
    IReadOnlyList<OperationInputData>? Inputs = null,
    OperationCostMode? CostMode = null,
    decimal? LumpUnitCost = null,
    decimal? MachineHourlyRate = null,
    decimal? WorkerHourlyRate = null);
