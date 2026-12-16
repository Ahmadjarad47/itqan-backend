using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Workstations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Workstations.Commands.UpdateWorkstation;

internal sealed class UpdateWorkstationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<UpdateWorkstationCommand, WorkstationResponse>
{
    public async ValueTask<Result<WorkstationResponse>> Handle(UpdateWorkstationCommand command, CancellationToken cancellationToken)
    {
        var workstation = await db.Workstations.Include(w => w.Rates).SingleOrDefaultAsync(w => w.Id == command.Id, cancellationToken);
        if (workstation is null)
        {
            return WorkstationErrors.NotFound;
        }

        if (!workstation.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        // No code sent: the station keeps its own.
        var code = string.IsNullOrWhiteSpace(command.Code) ? workstation.Code : command.Code.Trim();
        var check = await WorkstationChecks.CanSaveAsync(db, code, command.Name, command.DepartmentId, command.LineId, workstation.Id, cancellationToken);
        if (check.IsFailure)
        {
            return check.Error;
        }

        workstation.Update(code, command.Name, command.DepartmentId, command.LineId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return workstation.ToResponse(DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime));
    }
}
