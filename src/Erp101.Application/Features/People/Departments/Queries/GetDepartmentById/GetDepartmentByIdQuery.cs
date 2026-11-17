using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Departments.Common;

namespace Erp101.Application.Features.People.Departments.Queries.GetDepartmentById;

public sealed record GetDepartmentByIdQuery(Guid Id) : IQuery<DepartmentResponse>;
