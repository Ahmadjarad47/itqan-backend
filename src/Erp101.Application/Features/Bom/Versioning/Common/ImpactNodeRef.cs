using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Versioning.Common;

/// <summary>One end of a relation.</summary>
public sealed record ImpactNodeRef(Guid Id, string Code, string Name, NodeVariability? Variability);
