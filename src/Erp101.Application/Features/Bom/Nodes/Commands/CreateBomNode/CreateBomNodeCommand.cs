using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Nodes.Commands.CreateBomNode;

/// <summary>Adds a component under <paramref name="ParentId"/>. Without a code the server suggests one (B5).</summary>
public sealed record CreateBomNodeCommand(
    Guid ParentId,
    string? Code,
    string Name,
    string Description,
    Discipline Discipline,
    Guid? OwnerId,
    decimal Quantity,
    UnitOfMeasure Unit) : ICommand<BomNodeResponse>;
