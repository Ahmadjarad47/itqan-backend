using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjectCards;

/// <summary>
/// The project screen's cards, ordered by code. <c>ProgramId</c> keeps one program, <c>WithoutProgram</c> the projects
/// under none; the counts cover every project whatever the filter.
/// </summary>
public sealed record GetProjectCardsQuery(Guid? ProgramId, bool WithoutProgram, PageRequest Page) : IQuery<ProjectCardsResponse>;
