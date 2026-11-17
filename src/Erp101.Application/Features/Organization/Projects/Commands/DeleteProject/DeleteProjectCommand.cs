using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Organization.Projects.Commands.DeleteProject;

/// <summary>P6: only while in planning; its models and serial units go with it.</summary>
public sealed record DeleteProjectCommand(Guid Id, uint ExpectedVersion) : ICommand;
