using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.AddSerialUnits;

internal sealed class AddSerialUnitsCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<AddSerialUnitsCommand, ProjectModelResponse>
{
    public async ValueTask<Result<ProjectModelResponse>> Handle(AddSerialUnitsCommand command, CancellationToken cancellationToken)
    {
        var loaded = await ProjectModelLoader.ForChangeAsync(db, command.ModelId, command.ExpectedVersion, cancellationToken);
        if (loaded.IsFailure)
        {
            return loaded.Error;
        }

        var model = loaded.Value;
        var added = model.AddUnits(command.Count); // P8
        if (added.IsFailure)
        {
            return added.Error;
        }

        // P9: serials are unique everywhere. A renamed model can collide with another model's old serials.
        var serials = added.Value.Select(u => u.Serial).ToList();
        if (await db.ProjectModels.SelectMany(m => m.Units).AnyAsync(u => serials.Contains(u.Serial) && u.ModelId != model.Id, cancellationToken))
        {
            return ProjectModelErrors.SerialTaken;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return model.ToResponse();
    }
}
