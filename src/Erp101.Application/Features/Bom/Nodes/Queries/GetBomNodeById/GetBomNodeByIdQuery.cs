using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;

namespace Erp101.Application.Features.Bom.Nodes.Queries.GetBomNodeById;

/// <summary>The component page: the node, its path from the root and its direct children.</summary>
public sealed record GetBomNodeByIdQuery(Guid Id) : IQuery<BomNodeResponse>;
