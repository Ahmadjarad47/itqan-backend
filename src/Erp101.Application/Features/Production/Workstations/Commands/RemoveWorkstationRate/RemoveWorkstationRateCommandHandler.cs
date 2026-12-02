using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Workstations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Workstations.Commands.RemoveWorkstationRate;

internal sealed class RemoveWorkstationRateCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<RemoveWorkstationRateCommand, WorkstationResponse>
{
    public async ValueTask<Result<WorkstationResponse>> Handle(RemoveWorkstationRateCommand command, CancellationToken cancellationToken)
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

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var removed = workstation.RemoveRate(command.RateId, today); // L3
        if (removed.IsFailure)
        {
            return removed.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return workstation.ToResponse(today);
    }
}
