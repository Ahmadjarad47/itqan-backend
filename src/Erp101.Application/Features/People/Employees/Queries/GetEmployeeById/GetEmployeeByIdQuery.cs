using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Employees.Common;

namespace Erp101.Application.Features.People.Employees.Queries.GetEmployeeById;

public sealed record GetEmployeeByIdQuery(Guid Id) : IQuery<EmployeeResponse>;
