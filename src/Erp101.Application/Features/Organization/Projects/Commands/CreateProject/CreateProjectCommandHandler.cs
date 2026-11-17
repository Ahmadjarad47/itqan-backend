using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Projects.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Commands.CreateProject;

/// <summary>
/// Project and root are saved together (spec 03, B1): both or neither, so no project is ever left without a tree.
/// The root takes the project's code, so that code must be free among component codes too.
/// </summary>
internal sealed class CreateProjectCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateProjectCommand, ProjectResponse>
{
    public async ValueTask<Result<ProjectResponse>> Handle(CreateProjectCommand command, CancellationToken cancellationToken)
    {
        var code = command.Code.Trim();
        if (await db.Projects.AnyAsync(p => p.Code == code, cancellationToken) || await db.BomNodes.AnyAsync(n => n.Code == code, cancellationToken))
        {
            return ProjectErrors.CodeTaken; // P2, B4
        }

        var program = await ProjectChecks.ProgramExistsAsync(db, command.ProgramId, cancellationToken);
        if (program.IsFailure)
        {
            return program.Error;
        }

        var project = Project.Create(code, command.Name, command.Customer, command.ProgramId, command.ProductionQuantity, command.DueDate);
        var root = BomNode.CreateRoot(project.Id, project.Code, project.Name, command.Description, command.Discipline);
        db.Projects.Add(project);
        db.BomNodes.Add(root);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return project.ToResponse(root.Id);
    }
}
