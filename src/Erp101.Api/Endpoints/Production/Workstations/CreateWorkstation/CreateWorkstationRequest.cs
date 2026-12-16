namespace Erp101.Api.Endpoints.Production.Workstations.CreateWorkstation;

public sealed record CreateWorkstationRequest(string? Code, string Name, decimal HourlyRate, Guid? DepartmentId = null, Guid? LineId = null);
