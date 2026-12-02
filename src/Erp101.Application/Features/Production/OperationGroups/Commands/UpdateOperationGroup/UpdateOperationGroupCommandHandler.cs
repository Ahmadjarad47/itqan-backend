using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.OperationGroups.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.OperationGroups.Commands.UpdateOperationGroup;

internal sealed class UpdateOperationGroupCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateOperationGroupCommand, OperationGroupResponse>
{
    public async ValueTask<Result<OperationGroupResponse>> Handle(UpdateOperationGroupCommand command, CancellationToken cancellationToken)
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

        group.SetUnitCost(command.UnitCost);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var members = await db.Operations.AsNoTracking().Where(o => o.GroupId == group.Id).ToListAsync(cancellationToken);
        return group.ToResponse(members);
    }
}
