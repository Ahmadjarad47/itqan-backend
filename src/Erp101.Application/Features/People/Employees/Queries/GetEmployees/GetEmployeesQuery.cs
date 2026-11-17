using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;

namespace Erp101.Application.Features.People.Employees.Queries.GetEmployees;

/// <summary><paramref name="Search"/> matches name, title or email.</summary>
public sealed record GetEmployeesQuery(
    string? Search,
    Guid? DepartmentId,
    Guid? RoleId,
    bool? Active,
    PageRequest Page) : IQuery<PagedList<EmployeeListItem>>;
