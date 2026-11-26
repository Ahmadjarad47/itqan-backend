using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Suppliers.Common;

namespace Erp101.Application.Features.Procurement.Suppliers.Commands.UpdateSupplier;

public sealed record UpdateSupplierCommand(
    Guid Id,
    string Name,
    string Category,
    int Rating,
    string ContactPerson,
    string Phone,
    string Email,
    string City,
    uint ExpectedVersion) : ICommand<SupplierResponse>;
