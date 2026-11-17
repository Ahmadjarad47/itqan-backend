namespace Erp101.Application.Features.Bom.Nodes.Common;

/// <summary>A node on the path from the root (breadcrumb item).</summary>
public sealed record BomNodeLink(Guid Id, string Code, string Name);
