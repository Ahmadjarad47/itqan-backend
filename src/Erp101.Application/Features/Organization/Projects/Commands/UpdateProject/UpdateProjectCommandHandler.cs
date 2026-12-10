using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Projects.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Commands.UpdateProject;

internal sealed class UpdateProjectCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateProjectCommand, ProjectResponse>
{
    public async ValueTask<Result<ProjectResponse>> Handle(UpdateProjectCommand command, CancellationToken cancellationToken)
    {
        var project = await db.Projects.SingleOrDefaultAsync(p => p.Id == command.Id, cancellationToken);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        if (!project.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var program = await ProjectChecks.ProgramExistsAsync(db, command.ProgramId, cancellationToken);
        if (program.IsFailure)
        {
            return program.Error;
        }

        project.Update(command.Name, command.Customer, command.ProgramId, command.ProductionQuantity, command.DueDate, command.Status);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return project.ToResponse(await ProjectRoots.IdAsync(db, project.Id, cancellationToken), await ProjectRoots.SourceCodeAsync(db, project, cancellationToken));
    }
}
