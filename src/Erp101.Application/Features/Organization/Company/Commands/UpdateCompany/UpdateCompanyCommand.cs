using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Company.Common;

namespace Erp101.Application.Features.Organization.Company.Commands.UpdateCompany;

/// <summary><paramref name="ExpectedVersion"/> comes from If-Match.</summary>
public sealed record UpdateCompanyCommand(string Code, string Name, uint ExpectedVersion) : ICommand<CompanyResponse>;
