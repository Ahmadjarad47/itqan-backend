using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Projects.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Commands.CreateProject;

internal sealed class CreateProjectCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateProjectCommand, ProjectResponse>
{
    public async ValueTask<Result<ProjectResponse>> Handle(CreateProjectCommand command, CancellationToken cancellationToken)
    {
        var code = command.Code.Trim();
        if (await db.Projects.AnyAsync(p => p.Code == code, cancellationToken))
        {
            return ProjectErrors.CodeTaken; // P2
        }

        var program = await ProjectChecks.ProgramExistsAsync(db, command.ProgramId, cancellationToken);
        if (program.IsFailure)
        {
            return program.Error;
        }

        var project = Project.Create(code, command.Name, command.Customer, command.ProgramId, command.ProductionQuantity, command.DueDate);
        db.Projects.Add(project);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return project.ToResponse();
    }
}
