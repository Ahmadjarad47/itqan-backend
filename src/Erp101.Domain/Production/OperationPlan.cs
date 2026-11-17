namespace Erp101.Domain.Production;

/// <summary>The planning data of an operation: what, where, when and how long (not its progress or quality).</summary>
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
    string Instructions);
