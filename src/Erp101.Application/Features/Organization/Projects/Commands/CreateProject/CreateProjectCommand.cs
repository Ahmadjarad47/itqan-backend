using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Projects.Common;

namespace Erp101.Application.Features.Organization.Projects.Commands.CreateProject;

/// <summary>The project starts in planning. Its product tree root is created by part 03.</summary>
public sealed record CreateProjectCommand(
    string Code,
    string Name,
    string Customer,
    Guid? ProgramId,
    int ProductionQuantity,
    DateOnly DueDate) : ICommand<ProjectResponse>;
