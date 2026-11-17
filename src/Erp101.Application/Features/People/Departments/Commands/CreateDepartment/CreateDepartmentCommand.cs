using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Departments.Common;

namespace Erp101.Application.Features.People.Departments.Commands.CreateDepartment;

public sealed record CreateDepartmentCommand(string Name, string Icon) : ICommand<DepartmentResponse>;
