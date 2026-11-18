using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Materials.Commands.DeleteMaterial;

/// <summary>M5: only a card that never moved.</summary>
public sealed record DeleteMaterialCommand(Guid Id, uint ExpectedVersion) : ICommand;
