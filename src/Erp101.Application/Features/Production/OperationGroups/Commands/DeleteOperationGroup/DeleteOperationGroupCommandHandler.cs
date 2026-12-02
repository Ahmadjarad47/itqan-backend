using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.OperationGroups.Commands.DeleteOperationGroup;

internal sealed class DeleteOperationGroupCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteOperationGroupCommand>
{
    public async ValueTask<Result> Handle(DeleteOperationGroupCommand command, CancellationToken cancellationToken)
    {
        var group = await db.OperationGroups.SingleOrDefaultAsync(g => g.Id == command.Id, cancellationToken);
        if (group is null)
        {
            return OperationGroupErrors.NotFound;
        }

        if (!group.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        foreach (var operation in await db.Operations.Where(o => o.GroupId == group.Id).ToListAsync(cancellationToken))
        {
            operation.SetGroup(null);
        }

        db.OperationGroups.Remove(group);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
