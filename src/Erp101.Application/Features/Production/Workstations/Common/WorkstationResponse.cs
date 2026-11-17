namespace Erp101.Application.Features.Production.Workstations.Common;

/// <summary>One workstation. <see cref="Version"/> is sent as the ETag.</summary>
public sealed record WorkstationResponse(Guid Id, string Code, string Name, decimal HourlyRate, Guid DepartmentId, uint Version);
