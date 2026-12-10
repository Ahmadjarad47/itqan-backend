using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjectCards;

/// <summary>
/// The project screen's cards, ordered by code. <c>ProgramId</c> keeps one program, <c>WithoutProgram</c> the projects
/// under none; the counts cover every project of the kind (template unless production is asked, spec 19) whatever the other filters.
/// </summary>
public sealed record GetProjectCardsQuery(Guid? ProgramId, bool WithoutProgram, ProjectKind Kind, PageRequest Page) : IQuery<ProjectCardsResponse>;
