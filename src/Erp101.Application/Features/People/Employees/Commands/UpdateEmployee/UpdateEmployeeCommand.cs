using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Employees.Common;

namespace Erp101.Application.Features.People.Employees.Commands.UpdateEmployee;

/// <summary><paramref name="ExpectedVersion"/> comes from If-Match.</summary>
public sealed record UpdateEmployeeCommand(
    Guid Id,
    string Name,
    string Title,
    string Email,
    Guid DepartmentId,
    Guid RoleId,
    uint ExpectedVersion) : ICommand<EmployeeResponse>;
