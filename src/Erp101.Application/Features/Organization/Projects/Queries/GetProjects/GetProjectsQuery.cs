using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjects;

/// <summary><paramref name="Search"/> matches code, name or customer. Ordered by code. <paramref name="Kind"/> is template unless the caller asks for production copies (spec 19).</summary>
public sealed record GetProjectsQuery(
    string? Search,
    Guid? ProgramId,
    ProjectStatus? Status,
    ProjectKind Kind,
    PageRequest Page) : IQuery<PagedList<ProjectListItem>>;
