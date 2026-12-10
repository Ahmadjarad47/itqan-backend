namespace Erp101.Application.Features.Organization.Projects.Commands.CreateProductionCopy;

/// <summary>The new production copy and what was copied. <see cref="Version"/> is sent as the ETag of the new project.</summary>
public sealed record ProductionCopyResponse(
    Guid Id,
    string Code,
    int CopyNumber,
    int NodeCount,
    int VariableCount,
    int VersionCount,
    int FileCount,
    int OperationCount,
    uint Version);
