using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Commands.DeleteProject;

/// <summary>
/// Models and units are loaded and removed explicitly (not left to the database cascade) so every deleted
/// row is written to audit_log. Later parts add their own data (BOM, routings, tasks…) to this cascade.
/// </summary>
internal sealed class DeleteProjectCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteProjectCommand>
{
    public async ValueTask<Result> Handle(DeleteProjectCommand command, CancellationToken cancellationToken)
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

        var deletable = project.EnsureDeletable(); // P6
        if (deletable.IsFailure)
        {
            return deletable;
        }

        var models = await db.ProjectModels.Include(m => m.Units).Where(m => m.ProjectId == project.Id).ToListAsync(cancellationToken);
        db.ProjectModels.RemoveRange(models);
        db.Projects.Remove(project);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
