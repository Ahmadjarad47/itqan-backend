using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.SetRequisitionStatus;

internal sealed class SetRequisitionStatusCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<SetRequisitionStatusCommand, RequisitionResponse>
{
    public async ValueTask<Result<RequisitionResponse>> Handle(SetRequisitionStatusCommand command, CancellationToken cancellationToken)
    {
        var requisition = await db.Requisitions.Include(r => r.Lines).SingleOrDefaultAsync(r => r.Id == command.Id, cancellationToken);
        if (requisition is null)
        {
            return RequisitionErrors.NotFound;
        }

        if (!requisition.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var changed = requisition.ChangeStatus(command.Status); // Q3, Q4
        if (changed.IsFailure)
        {
            return changed.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await RequisitionView.BuildAsync(db, requisition, DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime), cancellationToken);
    }
}
