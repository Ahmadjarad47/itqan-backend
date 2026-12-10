using Erp101.Domain.Bom;
using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjectCards;

/// <summary>
/// One card with the figures of its product tree. <c>UnitCost</c> is null for a caller without costing.view.
/// </summary>
public sealed record ProjectCard(
    Guid Id,
    string Code,
    string Name,
    string Customer,
    Guid? ProgramId,
    ProjectStatus Status,
    DateOnly DueDate,
    int ProductionQuantity,
    Guid? RootNodeId,
    int Levels,
    int MainComponents,
    int Models,
    int Units,
    int Components,
    Guid? RootImageId,
    Discipline? RootDiscipline,
    decimal Progress,
    decimal? UnitCost,
    ProjectKind Kind = ProjectKind.Template,
    Guid? SourceProjectId = null,
    string? SourceCode = null,
    int? CopyNumber = null);
