namespace Erp101.Application.Features.Organization.Projects.Common;

/// <summary>What a production copy takes from its template (spec 19, T4).</summary>
internal sealed record ProductionCopyCounts(
    int NodeCount, int VariableCount, int VersionCount, int ImpactCount, int FileCount, long FileBytes, int OperationCount);
