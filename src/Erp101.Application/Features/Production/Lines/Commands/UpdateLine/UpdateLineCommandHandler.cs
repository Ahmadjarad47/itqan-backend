using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Lines.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Lines.Commands.UpdateLine;

internal sealed class UpdateLineCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<UpdateLineCommand, LineResponse>
{
    public async ValueTask<Result<LineResponse>> Handle(UpdateLineCommand command, CancellationToken cancellationToken)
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

        if (await LineChecks.NameTakenAsync(db, command.Name, line.Id, cancellationToken))
        {
            return LineErrors.NameTaken;
        }

        // No code sent: the line keeps its own.
        var code = string.IsNullOrWhiteSpace(command.Code) ? line.Code : command.Code.Trim();
        if (await db.Lines.AnyAsync(l => l.Code == code && l.Id != line.Id, cancellationToken))
        {
            return LineErrors.CodeTaken; // L1
        }

        line.Update(code, command.Name, command.Kind ?? line.Kind);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return line.ToResponse();
    }
}
