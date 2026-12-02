using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;

namespace Erp101.Application.Features.Bom.Versioning.Queries.GetProjectImpacts;

/// <summary>Spec 13: every relation of a project with its compatibility pairs (projects.view).</summary>
public sealed record GetProjectImpactsQuery(Guid ProjectId) : IQuery<IReadOnlyList<NodeImpactResponse>>;
