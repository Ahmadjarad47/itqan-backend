namespace Erp101.Application.Features.Organization.Programs.Common;

/// <summary>One program. <see cref="Version"/> is sent as the ETag.</summary>
public sealed record ProgramResponse(Guid Id, string Code, string Name, string Description, uint Version);
