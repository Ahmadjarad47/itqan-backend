using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Workstations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Workstations.Commands.CreateWorkstation;

internal sealed class CreateWorkstationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, INumberSequence sequence, TimeProvider time)
    : ICommandHandler<CreateWorkstationCommand, WorkstationResponse>
{
    public async ValueTask<Result<WorkstationResponse>> Handle(CreateWorkstationCommand command, CancellationToken cancellationToken)
    {
        // Checked first, so a refused station does not use up a number; a blank code matches nothing here and is generated afterwards (WS-001 ...).
        var code = command.Code?.Trim() ?? string.Empty;
        var check = await WorkstationChecks.CanSaveAsync(db, code, command.Name, command.DepartmentId, command.LineId, exceptId: null, cancellationToken);
        if (check.IsFailure)
        {
            return check.Error;
        }

        if (code.Length == 0)
        {
            code = await WorkstationCodes.NewCodeAsync(db, sequence, cancellationToken);
        }

        var workstation = Workstation.Create(code, command.Name, command.HourlyRate, command.DepartmentId, command.LineId); // L2: with its first price
        db.Workstations.Add(workstation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return workstation.ToResponse(DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime));
    }
}
