using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Departments.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Departments.Commands.UpdateDepartment;

internal sealed class UpdateDepartmentCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateDepartmentCommand, DepartmentResponse>
{
    public async ValueTask<Result<DepartmentResponse>> Handle(UpdateDepartmentCommand command, CancellationToken cancellationToken)
    {
        var department = await db.Departments.SingleOrDefaultAsync(d => d.Id == command.Id, cancellationToken);
        if (department is null)
        {
            return DepartmentErrors.NotFound;
        }

        if (!department.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var name = command.Name.Trim();
        if (await db.Departments.AnyAsync(d => d.Name == name && d.Id != command.Id, cancellationToken))
        {
            return DepartmentErrors.NameTaken; // R7
        }

        department.Update(name, command.Icon);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return department.ToResponse();
    }
}
