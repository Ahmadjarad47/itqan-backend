using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Operations.Commands.DeleteOperation;

internal sealed class DeleteOperationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteOperationCommand>
{
    public async ValueTask<Result> Handle(DeleteOperationCommand command, CancellationToken cancellationToken)
    {
        var operation = await db.Operations.Include(o => o.Inputs).SingleOrDefaultAsync(o => o.Id == command.Id, cancellationToken);
        if (operation is null)
        {
            return OperationErrors.NotFound;
        }

        if (!operation.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        await RoutingCleanup.RemoveAsync(db, [operation], deletedNodeIds: [], cancellationToken);
        await RoutingCleanup.DissolveSmallGroupAsync(db, operation, cancellationToken); // L13
        await TaskCleanup.RemoveForAsync(db, [], projectId: null, [operation.Id], [], cancellationToken); // spec 07, T11
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
