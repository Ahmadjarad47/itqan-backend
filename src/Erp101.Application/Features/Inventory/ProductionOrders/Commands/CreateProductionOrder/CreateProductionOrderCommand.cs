using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Commands.CreateProductionOrder;

/// <summary>
/// Spec 13, C17: signing a contract is making the order (projects.manage). The configuration must be complete and compatible (C12); the model is
/// found or made from it (C13) and the materials it needs are held at once (C19). A shortage does not stop it (C20).
/// </summary>
public sealed record CreateProductionOrderCommand(
    Guid ProjectId,
    IReadOnlyList<ConfigurationSelection> Selections,
    int Quantity,
    string? ModelName,
    string ContractRef,
    DateOnly ContractDate) : ICommand<ProductionOrderResponse>;
