using Erp101.Application.Common.Pagination;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjectCards;

public sealed record ProjectCardsResponse(ProjectCardCounts Counts, PagedList<ProjectCard> Page);
