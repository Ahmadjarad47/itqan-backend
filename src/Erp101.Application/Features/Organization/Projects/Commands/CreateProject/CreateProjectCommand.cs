using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Projects.Common;
using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Organization.Projects.Commands.CreateProject;

/// <summary>
/// The project starts in planning. Its product tree root is created with it (spec 03, B1):
/// <paramref name="Discipline"/> and <paramref name="Description"/> are the root's.
/// </summary>
public sealed record CreateProjectCommand(
    string Code,
    string Name,
    string Customer,
    Guid? ProgramId,
    int ProductionQuantity,
    DateOnly DueDate,
    Discipline Discipline,
    string Description) : ICommand<ProjectResponse>;
