using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.CatalogOptions.Common;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Commands.UpdateCatalogOption;

/// <summary>The list never changes. Existing card codes keep their old prefix.</summary>
public sealed record UpdateCatalogOptionCommand(Guid Id, string Name, string Code, uint ExpectedVersion) : ICommand<CatalogOptionResponse>;
