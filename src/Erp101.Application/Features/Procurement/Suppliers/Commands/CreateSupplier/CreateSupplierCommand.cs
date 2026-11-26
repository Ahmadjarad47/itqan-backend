using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Suppliers.Common;

namespace Erp101.Application.Features.Procurement.Suppliers.Commands.CreateSupplier;

/// <summary>The name is unique (409 Supplier.NameTaken); the rating is 1 to 5.</summary>
public sealed record CreateSupplierCommand(
    string Name,
    string Category,
    int Rating,
    string ContactPerson,
    string Phone,
    string Email,
    string City) : ICommand<SupplierResponse>;
