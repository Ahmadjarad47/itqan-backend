using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Company.Common;

namespace Erp101.Application.Features.Organization.Company.Queries.GetCompany;

public sealed record GetCompanyQuery : IQuery<CompanyResponse>;
