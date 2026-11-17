namespace Erp101.Application.Features.People.Departments.Common;

/// <summary>One department. <see cref="Version"/> is sent as the ETag.</summary>
public sealed record DepartmentResponse(Guid Id, string Name, string Icon, uint Version);
