namespace Erp101.Application.Features.Organization.Company.Common;

/// <summary>The company at the root of the hierarchy. <see cref="Version"/> is sent as the ETag.</summary>
public sealed record CompanyResponse(string Code, string Name, uint Version);
