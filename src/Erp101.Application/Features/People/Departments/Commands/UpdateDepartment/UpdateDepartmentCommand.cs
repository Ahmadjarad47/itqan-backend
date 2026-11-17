using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Departments.Common;

namespace Erp101.Application.Features.People.Departments.Commands.UpdateDepartment;

/// <summary><paramref name="ExpectedVersion"/> comes from If-Match.</summary>
public sealed record UpdateDepartmentCommand(Guid Id, string Name, string Icon, uint ExpectedVersion) : ICommand<DepartmentResponse>;
