using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Employees.Common;

namespace Erp101.Application.Features.People.Employees.Commands.CreateEmployee;

/// <summary>The administrator chooses the first password; the employee must change it at first sign-in.</summary>
public sealed record CreateEmployeeCommand(
    string Name,
    string Title,
    string Email,
    Guid DepartmentId,
    Guid RoleId,
    string Password) : ICommand<EmployeeResponse>;
