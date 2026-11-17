namespace Erp101.Application.Features.Bom.Nodes.Commands.DeleteBomNode;

/// <summary><see cref="DeletedCount"/> counts the component itself and all its descendants.</summary>
public sealed record DeleteBomNodeResponse(Guid ParentId, int DeletedCount);
