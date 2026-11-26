using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Suppliers.Common;

namespace Erp101.Application.Features.Procurement.Suppliers.Queries.GetSupplierById;

public sealed record GetSupplierByIdQuery(Guid Id) : IQuery<SupplierResponse>;
