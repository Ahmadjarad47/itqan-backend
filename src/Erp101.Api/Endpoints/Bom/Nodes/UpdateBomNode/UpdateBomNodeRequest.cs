using Erp101.Domain.Bom;

namespace Erp101.Api.Endpoints.Bom.Nodes.UpdateBomNode;

public sealed record UpdateBomNodeRequest(
    string Code,
    string Name,
    string? Description,
    Discipline Discipline,
    Guid? OwnerId,
    decimal Quantity,
    UnitOfMeasure Unit);
