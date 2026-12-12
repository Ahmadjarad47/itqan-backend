namespace Erp101.Application.Features.Production.Workstations.Queries.GetWorkstations;

public sealed record WorkstationListItem(
    Guid Id,
    string Code,
    string Name,
    // Its price today (L2).
    decimal HourlyRate,
    Guid? DepartmentId,
    string? DepartmentName,
    int OperationCount,
    // Spec 21: the operations usually done on it (its list in the station operations table).
    int StationOperationCount,
    Guid? LineId,
    string? LineName);
