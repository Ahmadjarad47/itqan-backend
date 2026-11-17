using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Nodes.Commands.UpdateBomNode;

/// <summary>The component's data (bom.edit). The parent never changes (B10); the decision has its own command.</summary>
public sealed record UpdateBomNodeCommand(
    Guid Id,
    string Code,
    string Name,
    string Description,
    Discipline Discipline,
    Guid? OwnerId,
    decimal Quantity,
    UnitOfMeasure Unit,
    uint ExpectedVersion) : ICommand<BomNodeResponse>;
