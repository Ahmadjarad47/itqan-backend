using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Commands.DeleteCatalogOption;

/// <summary>W6: an option used by cards stays.</summary>
public sealed record DeleteCatalogOptionCommand(Guid Id, uint ExpectedVersion) : ICommand;
