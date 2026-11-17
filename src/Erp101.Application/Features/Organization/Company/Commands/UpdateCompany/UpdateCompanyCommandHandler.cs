using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Company.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Company.Commands.UpdateCompany;

internal sealed class UpdateCompanyCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateCompanyCommand, CompanyResponse>
{
    public async ValueTask<Result<CompanyResponse>> Handle(UpdateCompanyCommand command, CancellationToken cancellationToken)
    {
        var company = await db.CompanyProfiles.SingleOrDefaultAsync(cancellationToken);
        if (company is null)
        {
            return CompanyErrors.NotSeeded;
        }

        if (!company.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        company.Update(command.Code, command.Name);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CompanyResponse(company.Code, company.Name, company.Version);
    }
}
