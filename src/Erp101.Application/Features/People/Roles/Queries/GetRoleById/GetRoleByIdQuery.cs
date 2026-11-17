using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Roles.Common;

namespace Erp101.Application.Features.People.Roles.Queries.GetRoleById;

public sealed record GetRoleByIdQuery(Guid Id) : IQuery<RoleResponse>;
