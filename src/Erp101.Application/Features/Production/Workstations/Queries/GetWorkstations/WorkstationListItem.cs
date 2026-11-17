namespace Erp101.Application.Features.Production.Workstations.Queries.GetWorkstations;

public sealed record WorkstationListItem(
    Guid Id,
    string Code,
    string Name,
    decimal HourlyRate,
    Guid DepartmentId,
    string DepartmentName,
    int OperationCount);
