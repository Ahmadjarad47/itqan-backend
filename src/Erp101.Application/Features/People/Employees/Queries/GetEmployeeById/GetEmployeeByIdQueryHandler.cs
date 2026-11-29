using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Employees.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Employees.Queries.GetEmployeeById;

internal sealed class GetEmployeeByIdQueryHandler(IApplicationDbContext db, IUserContext user, IAccessService access) : IQueryHandler<GetEmployeeByIdQuery, EmployeeResponse>
{
    public async ValueTask<Result<EmployeeResponse>> Handle(GetEmployeeByIdQuery query, CancellationToken cancellationToken)
    {
        var employee = await db.Employees.AsNoTracking().SingleOrDefaultAsync(e => e.Id == query.Id, cancellationToken);
        if (employee is null)
        {
            return EmployeeErrors.NotFound;
        }

        var response = employee.ToResponse();
        var maySee = user.UserId == employee.Id
            || (user.UserId is { } caller && (await access.GetAsync(caller, cancellationToken))?.Has(Permissions.AdminUsers) == true);
        return maySee ? response : response with { MustChangePassword = null };
    }
}
