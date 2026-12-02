using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Lines.Commands.DeleteLine;

internal sealed class DeleteLineCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteLineCommand>
{
    public async ValueTask<Result> Handle(DeleteLineCommand command, CancellationToken cancellationToken)
    {
        var line = await db.Lines.SingleOrDefaultAsync(l => l.Id == command.Id, cancellationToken);
        if (line is null)
        {
            return LineErrors.NotFound;
        }

        if (!line.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var stations = await db.Workstations.CountAsync(w => w.LineId == line.Id, cancellationToken);
        if (stations > 0)
        {
            return LineErrors.InUse(stations); // L1
        }

        db.Lines.Remove(line);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
