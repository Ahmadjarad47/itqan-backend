using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Employees.Common;

namespace Erp101.Application.Features.People.Employees.Commands.ResetEmployeePassword;

/// <summary>The employee must change it again at next sign-in; their open sessions end.</summary>
public sealed record ResetEmployeePasswordCommand(Guid Id, string NewPassword) : ICommand<EmployeeResponse>;
