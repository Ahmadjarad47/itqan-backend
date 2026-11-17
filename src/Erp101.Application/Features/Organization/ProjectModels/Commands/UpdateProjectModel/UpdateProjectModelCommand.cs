using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.UpdateProjectModel;

/// <summary>Existing serials keep their prefix when the code changes (P9). <paramref name="ExpectedVersion"/> comes from If-Match.</summary>
public sealed record UpdateProjectModelCommand(Guid Id, string Code, string Name, string Description, uint ExpectedVersion)
    : ICommand<ProjectModelResponse>;
