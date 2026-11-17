using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.UpdateProjectModel;

internal sealed class UpdateProjectModelCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateProjectModelCommand, ProjectModelResponse>
{
    public async ValueTask<Result<ProjectModelResponse>> Handle(UpdateProjectModelCommand command, CancellationToken cancellationToken)
    {
        var loaded = await ProjectModelLoader.ForChangeAsync(db, command.Id, command.ExpectedVersion, cancellationToken);
        if (loaded.IsFailure)
        {
            return loaded.Error;
        }

        var code = command.Code.Trim();
        if (await db.ProjectModels.AnyAsync(m => m.Code == code && m.Id != command.Id, cancellationToken))
        {
            return ProjectModelErrors.CodeTaken; // P7
        }

        var model = loaded.Value;
        model.Update(code, command.Name, command.Description);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return model.ToResponse();
    }
}
