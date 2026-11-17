using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Programs.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Programs.Commands.UpdateProgram;

internal sealed class UpdateProgramCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateProgramCommand, ProgramResponse>
{
    public async ValueTask<Result<ProgramResponse>> Handle(UpdateProgramCommand command, CancellationToken cancellationToken)
    {
        var program = await db.Programs.SingleOrDefaultAsync(p => p.Id == command.Id, cancellationToken);
        if (program is null)
        {
            return ProgramErrors.NotFound;
        }

        if (!program.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var code = command.Code.Trim();
        if (await db.Programs.AnyAsync(p => p.Code == code && p.Id != command.Id, cancellationToken))
        {
            return ProgramErrors.CodeTaken; // P1
        }

        program.Update(code, command.Name, command.Description);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return program.ToResponse();
    }
}
