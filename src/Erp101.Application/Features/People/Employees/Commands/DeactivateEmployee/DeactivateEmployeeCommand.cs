using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Employees.Common;

namespace Erp101.Application.Features.People.Employees.Commands.DeactivateEmployee;

/// <summary>R4, R5, R10: the employee can no longer sign in and every open session ends.</summary>
public sealed record DeactivateEmployeeCommand(Guid Id, uint ExpectedVersion) : ICommand<EmployeeResponse>;
