using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.StationOperations.Commands.CreateStationOperation;

internal sealed class CreateStationOperationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateStationOperationCommand, StationOperationResponse>
{
    public async ValueTask<Result<StationOperationResponse>> Handle(CreateStationOperationCommand command, CancellationToken cancellationToken)
    {
        if (!await db.Workstations.AnyAsync(w => w.Id == command.WorkstationId, cancellationToken))
        {
            return StationOperationErrors.WorkstationNotFound;
        }

        if (await StationOperationReader.NameTakenAsync(db, command.WorkstationId, command.Name, exceptId: null, cancellationToken))
        {
            return StationOperationErrors.NameTaken;
        }

        var operation = StationOperation.Create(
            command.WorkstationId,
            await StationOperationReader.NextOrderAsync(db, command.WorkstationId, cancellationToken),
            command.Name,
            command.SetupMinutes ?? StationOperation.DefaultSetupMinutes,
            command.RunMinutesPerUnit ?? StationOperation.DefaultRunMinutesPerUnit);
        db.StationOperations.Add(operation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await StationOperationReader.OneAsync(db, operation.Id, cancellationToken);
    }
}
