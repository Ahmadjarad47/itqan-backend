using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjects;

/// <summary>
/// <see cref="Levels"/> is the number of levels in the product tree (1 for the root alone) and
/// <see cref="MainComponents"/> the root's direct children, as the front end's project list shows.
/// </summary>
public sealed record ProjectListItem(
    Guid Id,
    string Code,
    string Name,
    string Customer,
    Guid? ProgramId,
    string? ProgramCode,
    int ProductionQuantity,
    DateOnly DueDate,
    ProjectStatus Status,
    int ModelCount,
    Guid? RootNodeId,
    int Levels,
    int MainComponents,
    ProjectKind Kind = ProjectKind.Template,
    Guid? SourceProjectId = null,
    string? SourceCode = null,
    int? CopyNumber = null);
