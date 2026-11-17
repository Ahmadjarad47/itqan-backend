using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Employees.Common;

namespace Erp101.Application.Features.People.Employees.Commands.ActivateEmployee;

public sealed record ActivateEmployeeCommand(Guid Id, uint ExpectedVersion) : ICommand<EmployeeResponse>;
