using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;

namespace Erp101.Application.Features.Organization.ProjectModels.Queries.GetProjectModelById;

public sealed record GetProjectModelByIdQuery(Guid Id) : IQuery<ProjectModelResponse>;
