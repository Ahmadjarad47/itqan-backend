using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.People.Departments.Commands.DeleteDepartment;

/// <summary>R8: refused while the department has employees.</summary>
public sealed record DeleteDepartmentCommand(Guid Id, uint ExpectedVersion) : ICommand;
