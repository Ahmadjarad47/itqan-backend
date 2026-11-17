using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Projects.Common;
using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Commands.UpdateProject;

/// <summary>
/// Everything but the code. A null <paramref name="ProgramId"/> takes the project out of any program (P5).
/// <paramref name="ExpectedVersion"/> comes from If-Match.
/// </summary>
public sealed record UpdateProjectCommand(
    Guid Id,
    string Name,
    string Customer,
    Guid? ProgramId,
    int ProductionQuantity,
    DateOnly DueDate,
    ProjectStatus Status,
    uint ExpectedVersion) : ICommand<ProjectResponse>;
