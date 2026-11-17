using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Workstations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Workstations.Commands.CreateWorkstation;

internal sealed class CreateWorkstationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateWorkstationCommand, WorkstationResponse>
{
    public async ValueTask<Result<WorkstationResponse>> Handle(CreateWorkstationCommand command, CancellationToken cancellationToken)
    {
        var code = command.Code.Trim();
        var check = await WorkstationChecks.CanSaveAsync(db, code, command.DepartmentId, exceptId: null, cancellationToken);
        if (check.IsFailure)
        {
            return check.Error;
        }

        var workstation = Workstation.Create(code, command.Name, command.HourlyRate, command.DepartmentId);
        db.Workstations.Add(workstation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return workstation.ToResponse();
    }
}
