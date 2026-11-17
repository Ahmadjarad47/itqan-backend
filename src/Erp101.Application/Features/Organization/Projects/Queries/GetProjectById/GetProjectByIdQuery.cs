using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Projects.Common;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjectById;

public sealed record GetProjectByIdQuery(Guid Id) : IQuery<ProjectResponse>;
