using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;

namespace Erp101.Application.Features.Bom.Versioning.Queries.GetNodeImpact;

/// <summary>Spec 13: one relation with its matrix; the ETag to send back with a matrix change (projects.view).</summary>
public sealed record GetNodeImpactQuery(Guid Id) : IQuery<NodeImpactResponse>;
