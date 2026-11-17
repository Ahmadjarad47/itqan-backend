using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.RemoveSerialUnit;

internal sealed class RemoveSerialUnitCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<RemoveSerialUnitCommand, ProjectModelResponse>
{
    public async ValueTask<Result<ProjectModelResponse>> Handle(RemoveSerialUnitCommand command, CancellationToken cancellationToken)
    {
        var loaded = await ProjectModelLoader.ForChangeAsync(db, command.ModelId, command.ExpectedVersion, cancellationToken);
        if (loaded.IsFailure)
        {
            return loaded.Error;
        }

        var model = loaded.Value;
        var removed = model.RemoveUnit(command.UnitId);
        if (removed.IsFailure)
        {
            return removed.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return model.ToResponse();
    }
}
