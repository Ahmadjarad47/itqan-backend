using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.CreateProjectModel;

/// <summary>P7: without <paramref name="Code"/> the server suggests &lt;project code&gt;.&lt;n&gt;.</summary>
public sealed record CreateProjectModelCommand(Guid ProjectId, string? Code, string Name, string Description)
    : ICommand<ProjectModelResponse>;
