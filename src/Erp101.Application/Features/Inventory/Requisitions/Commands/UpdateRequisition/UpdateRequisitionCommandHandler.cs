using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.UpdateRequisition;

internal sealed class UpdateRequisitionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<UpdateRequisitionCommand, RequisitionResponse>
{
    public async ValueTask<Result<RequisitionResponse>> Handle(UpdateRequisitionCommand command, CancellationToken cancellationToken)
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

        var data = new RequisitionData(
            command.DepartmentId, command.Requester, command.ProjectId, command.RequestDate, command.DueDate, command.WarehouseId, command.Notes,
            [.. command.Lines.Select(l => (l.MaterialId, l.Quantity, l.Note ?? string.Empty))]);
        var references = await RequisitionChecks.ReferencesExistAsync(db, data, cancellationToken);
        if (references.IsFailure)
        {
            return references.Error;
        }

        var updated = requisition.Update(data); // Q5
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await RequisitionView.BuildAsync(db, requisition, DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime), cancellationToken);
    }
}
