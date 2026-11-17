using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Departments.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Departments.Queries.GetDepartmentById;

internal sealed class GetDepartmentByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetDepartmentByIdQuery, DepartmentResponse>
{
    public async ValueTask<Result<DepartmentResponse>> Handle(GetDepartmentByIdQuery query, CancellationToken cancellationToken)
    {
        var department = await db.Departments.AsNoTracking().SingleOrDefaultAsync(d => d.Id == query.Id, cancellationToken);
        return department is null ? DepartmentErrors.NotFound : department.ToResponse();
    }
}
