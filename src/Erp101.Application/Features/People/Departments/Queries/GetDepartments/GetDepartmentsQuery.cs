using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.People.Departments.Queries.GetDepartments;

/// <summary>Every department by name, with its employee count.</summary>
public sealed record GetDepartmentsQuery : IQuery<IReadOnlyList<DepartmentListItem>>;
