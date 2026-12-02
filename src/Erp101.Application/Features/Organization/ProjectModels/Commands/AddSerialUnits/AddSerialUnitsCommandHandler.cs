using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.AddSerialUnits;

internal sealed class AddSerialUnitsCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks)
    : ICommandHandler<AddSerialUnitsCommand, ProjectModelResponse>
{
    // One transaction under the project's numbering lock: two models of the project never take the same number (spec 13, C15).
    public async ValueTask<Result<ProjectModelResponse>> Handle(AddSerialUnitsCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<ProjectModelResponse>> RunAsync(AddSerialUnitsCommand command, CancellationToken cancellationToken)
    {
        var loaded = await ProjectModelLoader.ForChangeAsync(db, command.ModelId, command.ExpectedVersion, cancellationToken);
        if (loaded.IsFailure)
        {
            return loaded.Error;
        }

        var model = loaded.Value;
        await locks.LockAsync(SerialNumbers.Lock, model.ProjectId, cancellationToken);
        var projectCode = await db.Projects.Where(p => p.Id == model.ProjectId).Select(p => p.Code).SingleAsync(cancellationToken);
        var highest = await SerialNumbers.HighestAsync(db, model.ProjectId, cancellationToken);
        var added = model.AddUnits(command.Count, projectCode, highest); // P8, C15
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
