using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Departments.Commands.DeleteDepartment;

internal sealed class DeleteDepartmentCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks)
    : ICommandHandler<DeleteDepartmentCommand>
{
    // One transaction: what is checked here stays true until the change is saved (see IDbLocks).
    public async ValueTask<Result> Handle(DeleteDepartmentCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result> RunAsync(DeleteDepartmentCommand command, CancellationToken cancellationToken)
    {
        await locks.LockRowAsync<Department>(command.Id, RowLock.Update, cancellationToken);

        var department = await db.Departments.SingleOrDefaultAsync(d => d.Id == command.Id, cancellationToken);
        if (department is null)
        {
            return DepartmentErrors.NotFound;
        }

        if (!department.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var employees = await db.Employees.CountAsync(e => e.DepartmentId == command.Id, cancellationToken);
        if (employees > 0)
        {
            return DepartmentErrors.HasEmployees(employees); // R8
        }

        var workstations = await db.Workstations.CountAsync(w => w.DepartmentId == command.Id, cancellationToken);
        var operations = await db.Operations.CountAsync(o => o.DepartmentId == command.Id, cancellationToken);
        if (workstations + operations > 0)
        {
            return DepartmentErrors.HasProduction(workstations, operations);
        }

        var tasks = await db.Tasks.CountAsync(t => t.DepartmentId == command.Id, cancellationToken);
        if (tasks > 0)
        {
            return DepartmentErrors.HasTasks(tasks);
        }

        db.Departments.Remove(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
