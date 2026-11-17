namespace Erp101.Application.Features.Bom.Nodes.Queries.GetProjectTree;

/// <summary>
/// <see cref="Levels"/> counts the root's level too (a tree of the root alone has 1). The client builds the tree
/// from <see cref="Nodes"/> with <c>parentId</c>; the order is already depth first.
/// </summary>
public sealed record ProjectTreeResponse(Guid ProjectId, Guid RootNodeId, int Levels, int NodeCount, IReadOnlyList<ProjectTreeNode> Nodes);
