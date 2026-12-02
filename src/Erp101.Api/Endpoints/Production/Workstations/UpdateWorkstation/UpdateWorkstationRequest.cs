namespace Erp101.Api.Endpoints.Production.Workstations.UpdateWorkstation;

public sealed record UpdateWorkstationRequest(string Code, string Name, Guid DepartmentId, Guid? LineId = null);
