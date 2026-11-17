using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.CreateProjectModel;

internal sealed class CreateProjectModelCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateProjectModelCommand, ProjectModelResponse>
{
    public async ValueTask<Result<ProjectModelResponse>> Handle(CreateProjectModelCommand command, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == command.ProjectId, cancellationToken);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        var code = string.IsNullOrWhiteSpace(command.Code)
            ? ProjectModel.SuggestCode(project.Code, await db.ProjectModels.CountAsync(m => m.ProjectId == project.Id, cancellationToken))
            : command.Code.Trim();

        if (await db.ProjectModels.AnyAsync(m => m.Code == code, cancellationToken))
        {
            return ProjectModelErrors.CodeTaken; // P7
        }

        var model = ProjectModel.Create(project.Id, code, command.Name, command.Description);
        db.ProjectModels.Add(model);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return model.ToResponse();
    }
}
