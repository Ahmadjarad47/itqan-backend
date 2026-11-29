using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Common;
using Erp101.Application.Features.People.Employees.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Employees.Commands.DeactivateEmployee;

internal sealed class DeactivateEmployeeCommandHandler(
    IApplicationDbContext db,
    IUnitOfWork unitOfWork,
    IUserContext user,
    ITokenService tokens,
    IAccessService access) : ICommandHandler<DeactivateEmployeeCommand, EmployeeResponse>
{
    public async ValueTask<Result<EmployeeResponse>> Handle(DeactivateEmployeeCommand command, CancellationToken cancellationToken)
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

        var lastAdmin = await EmployeeChecks.EnsureNotLastAdministratorAsync(db, employee, employee.RoleId, staysActive: false, cancellationToken);
        if (lastAdmin.IsFailure)
        {
            return lastAdmin.Error; // R4
        }

        var deactivated = employee.Deactivate(user.UserId); // R5
        if (deactivated.IsFailure)
        {
            return deactivated.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await tokens.RevokeAllAsync(employee.Id, cancellationToken); // R10
        await access.InvalidateAsync(employee.Id, cancellationToken);
        return employee.ToResponse();
    }
}
