using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Workstations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Workstations.Commands.AddWorkstationRate;

internal sealed class AddWorkstationRateCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<AddWorkstationRateCommand, WorkstationResponse>
{
    public async ValueTask<Result<WorkstationResponse>> Handle(AddWorkstationRateCommand command, CancellationToken cancellationToken)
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

        var added = workstation.AddRate(command.Rate, command.EffectiveFrom); // L3
        if (added.IsFailure)
        {
            return added.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return workstation.ToResponse(DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime));
    }
}
