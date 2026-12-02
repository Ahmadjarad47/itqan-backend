using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;

namespace Erp101.Application.Features.Bom.Versioning.Commands.UpdateNodeImpact;

/// <summary>Spec 13: the description of a relation. The two ends never change; delete and make it again.</summary>
public sealed record UpdateNodeImpactCommand(Guid Id, string Description, uint ExpectedVersion) : ICommand<NodeImpactResponse>;
