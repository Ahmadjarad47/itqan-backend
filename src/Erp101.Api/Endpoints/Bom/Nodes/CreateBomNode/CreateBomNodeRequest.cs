using Erp101.Domain.Bom;

namespace Erp101.Api.Endpoints.Bom.Nodes.CreateBomNode;

/// <summary>Without <see cref="Code"/> the server suggests one.</summary>
public sealed record CreateBomNodeRequest(
    string? Code,
    string Name,
    string? Description,
    Discipline Discipline,
    Guid? OwnerId,
    decimal Quantity,
    UnitOfMeasure Unit);
