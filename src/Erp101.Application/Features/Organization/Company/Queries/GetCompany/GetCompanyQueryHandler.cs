using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Company.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Company.Queries.GetCompany;

internal sealed class GetCompanyQueryHandler(IApplicationDbContext db) : IQueryHandler<GetCompanyQuery, CompanyResponse>
{
    public async ValueTask<Result<CompanyResponse>> Handle(GetCompanyQuery query, CancellationToken cancellationToken)
    {
        var company = await db.CompanyProfiles.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        return company is null ? CompanyErrors.NotSeeded : new CompanyResponse(company.Code, company.Name, company.Version);
    }
}
