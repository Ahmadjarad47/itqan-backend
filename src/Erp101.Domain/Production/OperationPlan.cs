namespace Erp101.Domain.Production;

/// <summary>
/// The planning data of an operation: what, where, when, how long and at what price (not its progress or quality). The machine and
/// worker rates are the operation's own (spec 12, L5): changing a station's price never changes them.
/// </summary>
public sealed record OperationPlan(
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
    OperationCostMode CostMode = OperationCostMode.Hourly,
    decimal LumpUnitCost = 0,
    decimal MachineHourlyRate = 0,
    decimal WorkerHourlyRate = 0);
