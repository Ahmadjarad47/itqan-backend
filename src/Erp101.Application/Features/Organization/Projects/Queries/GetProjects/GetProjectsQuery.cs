using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjects;

/// <summary><paramref name="Search"/> matches code, name or customer. Ordered by code.</summary>
public sealed record GetProjectsQuery(
    string? Search,
    Guid? ProgramId,
    ProjectStatus? Status,
    PageRequest Page) : IQuery<PagedList<ProjectListItem>>;
