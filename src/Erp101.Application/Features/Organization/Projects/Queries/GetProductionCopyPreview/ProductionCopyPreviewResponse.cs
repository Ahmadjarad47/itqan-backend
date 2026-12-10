namespace Erp101.Application.Features.Organization.Projects.Queries.GetProductionCopyPreview;

/// <summary>
/// What the copy would take and which codes would collide. <see cref="Prefix"/> is the new prefix (empty while no code is typed);
/// <see cref="Conflicts"/> are the component codes the copy would give that already exist (empty while no code is typed).
/// </summary>
public sealed record ProductionCopyPreviewResponse(
    int NodeCount,
    int VariableCount,
    int VersionCount,
    int ImpactCount,
    int FileCount,
    long FileBytes,
    int OperationCount,
    string Prefix,
    IReadOnlyList<string> Conflicts);
