using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.StationOperations.Commands.UpdateStationOperation;

internal sealed class UpdateStationOperationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateStationOperationCommand, StationOperationResponse>
{
    public async ValueTask<Result<StationOperationResponse>> Handle(UpdateStationOperationCommand command, CancellationToken cancellationToken)
    {
        var operation = await db.StationOperations.SingleOrDefaultAsync(o => o.Id == command.Id, cancellationToken);
        if (operation is null)
        {
            return StationOperationErrors.NotFound;
        }

        if (!operation.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        if (command.WorkstationId != operation.WorkstationId && !await db.Workstations.AnyAsync(w => w.Id == command.WorkstationId, cancellationToken))
        {
            return StationOperationErrors.WorkstationNotFound;
        }

        if (await StationOperationReader.NameTakenAsync(db, command.WorkstationId, command.Name, operation.Id, cancellationToken))
        {
            return StationOperationErrors.NameTaken;
        }

        if (command.WorkstationId != operation.WorkstationId)
        {
            operation.MoveTo(command.WorkstationId, await StationOperationReader.NextOrderAsync(db, command.WorkstationId, cancellationToken));
        }

        operation.Update(
            command.Name,
            command.SetupMinutes ?? operation.SetupMinutes,
            command.RunMinutesPerUnit ?? operation.RunMinutesPerUnit);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await StationOperationReader.OneAsync(db, operation.Id, cancellationToken);
    }
}
