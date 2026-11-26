using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Procurement.Suppliers.Commands.DeleteSupplier;

/// <summary>R13: refused while any purchase request uses the supplier (a contact, a quote or the chosen one).</summary>
public sealed record DeleteSupplierCommand(Guid Id, uint ExpectedVersion) : ICommand;
