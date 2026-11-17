using Erp101.Domain.Organization;
using FluentValidation;

namespace Erp101.Application.Features.Organization.Company.Commands.UpdateCompany;

internal sealed class UpdateCompanyCommandValidator : AbstractValidator<UpdateCompanyCommand>
{
    public UpdateCompanyCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaximumLength(CompanyProfile.CodeMaxLength);
        RuleFor(c => c.Name).NotEmpty().MaximumLength(CompanyProfile.NameMaxLength);
    }
}
