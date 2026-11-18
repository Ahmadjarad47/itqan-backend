using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.CreateRequisition;

internal sealed class CreateRequisitionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<CreateRequisitionCommand, RequisitionResponse>
{
    public async ValueTask<Result<RequisitionResponse>> Handle(CreateRequisitionCommand command, CancellationToken cancellationToken)
    {
        var data = new RequisitionData(
            command.DepartmentId, command.Requester, command.ProjectId, command.RequestDate, command.DueDate, command.WarehouseId, command.Notes,
            [.. command.Lines.Select(l => (l.MaterialId, l.Quantity, l.Note ?? string.Empty))]);
        var references = await RequisitionChecks.ReferencesExistAsync(db, data, cancellationToken);
        if (references.IsFailure)
        {
            return references.Error;
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var number = command.Origin == RequisitionOrigin.Paper
            ? command.Number!.Trim()
            : await RequisitionChecks.NextNumberAsync(db, command.RequestDate.Year, cancellationToken);
        if (await db.Requisitions.AnyAsync(r => r.Number == number, cancellationToken))
        {
            return RequisitionErrors.NumberTaken; // Q1
        }

        var requisition = Requisition.Create(command.Origin, number, data);
        db.Requisitions.Add(requisition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await RequisitionView.BuildAsync(db, requisition, today, cancellationToken);
    }
}
