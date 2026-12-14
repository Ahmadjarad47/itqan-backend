using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Workstations.Commands.DeleteWorkstation;

internal sealed class DeleteWorkstationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteWorkstationCommand>
{
    public async ValueTask<Result> Handle(DeleteWorkstationCommand command, CancellationToken cancellationToken)
    {
        var workstation = await db.Workstations.SingleOrDefaultAsync(w => w.Id == command.Id, cancellationToken);
        if (workstation is null)
        {
            return WorkstationErrors.NotFound;
        }

        if (!workstation.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var operations = await db.Operations.CountAsync(o => o.WorkstationId == workstation.Id, cancellationToken);
        if (operations > 0)
        {
            return WorkstationErrors.InUse(operations); // R13
        }

        var stationOperations = await db.StationOperations.CountAsync(o => o.WorkstationId == workstation.Id, cancellationToken);
        if (stationOperations > 0)
        {
            return WorkstationErrors.HasStationOperations(stationOperations); // spec 21, S13
        }

        db.Workstations.Remove(workstation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
