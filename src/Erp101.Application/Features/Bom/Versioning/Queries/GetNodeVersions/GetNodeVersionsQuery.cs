using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;

namespace Erp101.Application.Features.Bom.Versioning.Queries.GetNodeVersions;

/// <summary>The versions of a component, retired ones included, oldest first (projects.view).</summary>
public sealed record GetNodeVersionsQuery(Guid NodeId) : IQuery<IReadOnlyList<NodeVersionResponse>>;
