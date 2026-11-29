using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Common;
using Erp101.Application.Features.People.Employees.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Employees.Commands.ActivateEmployee;

internal sealed class ActivateEmployeeCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IUserContext user, IAccessService access)
    : ICommandHandler<ActivateEmployeeCommand, EmployeeResponse>
{
    public async ValueTask<Result<EmployeeResponse>> Handle(ActivateEmployeeCommand command, CancellationToken cancellationToken)
    {
        var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == command.Id, cancellationToken);
        if (employee is null)
        {
            return EmployeeErrors.NotFound;
        }

        if (!employee.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var allowed = await PrivilegeGuard.EnsureCoversRoleAsync(db, user, access, employee.RoleId, cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error; // R12
        }

        employee.Activate();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await access.InvalidateAsync(employee.Id, CancellationToken.None); // committed: do it even if the client has gone
        return employee.ToResponse();
    }
}
