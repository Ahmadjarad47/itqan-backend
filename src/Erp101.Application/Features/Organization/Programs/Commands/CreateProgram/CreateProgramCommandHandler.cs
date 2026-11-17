using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Programs.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Programs.Commands.CreateProgram;

internal sealed class CreateProgramCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateProgramCommand, ProgramResponse>
{
    public async ValueTask<Result<ProgramResponse>> Handle(CreateProgramCommand command, CancellationToken cancellationToken)
    {
        var code = command.Code.Trim();
        if (await db.Programs.AnyAsync(p => p.Code == code, cancellationToken))
        {
            return ProgramErrors.CodeTaken; // P1
        }

        var program = Program.Create(code, command.Name, command.Description);
        db.Programs.Add(program);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return program.ToResponse();
    }
}
