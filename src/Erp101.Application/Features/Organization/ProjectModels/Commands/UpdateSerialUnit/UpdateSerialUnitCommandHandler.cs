using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.UpdateSerialUnit;

internal sealed class UpdateSerialUnitCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateSerialUnitCommand, ProjectModelResponse>
{
    public async ValueTask<Result<ProjectModelResponse>> Handle(UpdateSerialUnitCommand command, CancellationToken cancellationToken)
    {
        var loaded = await ProjectModelLoader.ForChangeAsync(db, command.ModelId, command.ExpectedVersion, cancellationToken);
        if (loaded.IsFailure)
        {
            return loaded.Error;
        }

        var model = loaded.Value;
        var updated = model.UpdateUnit(command.UnitId, command.Status, command.Note);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return model.ToResponse();
    }
}
