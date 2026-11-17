using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.DeleteProjectModel;

/// <summary>P10: the model goes with all its units.</summary>
public sealed record DeleteProjectModelCommand(Guid Id, uint ExpectedVersion) : ICommand;
