using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.StationOperations.Commands.DeleteStationOperation;

internal sealed class DeleteStationOperationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteStationOperationCommand>
{
    public async ValueTask<Result> Handle(DeleteStationOperationCommand command, CancellationToken cancellationToken)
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

        db.StationOperations.Remove(operation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
