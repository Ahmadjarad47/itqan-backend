using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Lines.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Lines.Commands.CreateLine;

internal sealed class CreateLineCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, INumberSequence sequence)
    : ICommandHandler<CreateLineCommand, LineResponse>
{
    public async ValueTask<Result<LineResponse>> Handle(CreateLineCommand command, CancellationToken cancellationToken)
    {
        if (await LineChecks.NameTakenAsync(db, command.Name, exceptId: null, cancellationToken))
        {
            return LineErrors.NameTaken;
        }

        string code;
        if (string.IsNullOrWhiteSpace(command.Code))
        {
            code = await LineChecks.NewCodeAsync(db, sequence, cancellationToken);
        }
        else
        {
            code = command.Code.Trim();
            if (await db.Lines.AnyAsync(l => l.Code == code, cancellationToken))
            {
                return LineErrors.CodeTaken; // L1
            }
        }

        var line = Line.Create(code, command.Name, command.Kind);
        db.Lines.Add(line);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return line.ToResponse();
    }
}
