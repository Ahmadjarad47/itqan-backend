using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Programs.Commands.DeleteProgram;

internal sealed class DeleteProgramCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteProgramCommand>
{
    public async ValueTask<Result> Handle(DeleteProgramCommand command, CancellationToken cancellationToken)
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

        var projects = await db.Projects.CountAsync(p => p.ProgramId == command.Id, cancellationToken);
        if (projects > 0)
        {
            return ProgramErrors.HasProjects(projects); // P4
        }

        db.Programs.Remove(program);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
