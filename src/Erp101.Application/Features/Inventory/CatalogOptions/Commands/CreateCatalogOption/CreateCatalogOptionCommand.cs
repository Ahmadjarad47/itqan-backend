using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.CatalogOptions.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Commands.CreateCatalogOption;

public sealed record CreateCatalogOptionCommand(CatalogList List, string Name, string Code) : ICommand<CatalogOptionResponse>;
