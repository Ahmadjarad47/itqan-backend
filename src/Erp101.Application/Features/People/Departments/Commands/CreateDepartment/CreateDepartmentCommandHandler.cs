using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Departments.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Departments.Commands.CreateDepartment;

internal sealed class CreateDepartmentCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateDepartmentCommand, DepartmentResponse>
{
    public async ValueTask<Result<DepartmentResponse>> Handle(CreateDepartmentCommand command, CancellationToken cancellationToken)
    {
        var name = command.Name.Trim();
        if (await db.Departments.AnyAsync(d => d.Name == name, cancellationToken))
        {
            return DepartmentErrors.NameTaken; // R7
        }

        var department = Department.Create(name, command.Icon);
        db.Departments.Add(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return department.ToResponse();
    }
}
