using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.StationOperations.Commands.MoveStationOperation;

internal sealed class MoveStationOperationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<MoveStationOperationCommand, StationOperationResponse>
{
    public async ValueTask<Result<StationOperationResponse>> Handle(MoveStationOperationCommand command, CancellationToken cancellationToken)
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

        var siblings = db.StationOperations.Where(o => o.WorkstationId == operation.WorkstationId && o.Id != operation.Id);
        var neighbour = command.Step < 0
            ? await siblings.Where(o => o.Order <= operation.Order).OrderByDescending(o => o.Order).FirstOrDefaultAsync(cancellationToken)
            : await siblings.Where(o => o.Order >= operation.Order).OrderBy(o => o.Order).FirstOrDefaultAsync(cancellationToken);
        if (neighbour is not null)
        {
            var (mine, theirs) = (operation.Order, neighbour.Order);
            if (mine == theirs)
            {
                // Equal orders (rows saved at once): the mover just steps past its neighbour.
                operation.MoveTo(operation.WorkstationId, theirs + command.Step);
            }
            else
            {
                operation.MoveTo(operation.WorkstationId, theirs);
                neighbour.MoveTo(neighbour.WorkstationId, mine);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await StationOperationReader.OneAsync(db, operation.Id, cancellationToken);
    }
}
