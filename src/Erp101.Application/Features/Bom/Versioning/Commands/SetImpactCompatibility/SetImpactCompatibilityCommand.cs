using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;

namespace Erp101.Application.Features.Bom.Versioning.Commands.SetImpactCompatibility;

/// <summary>Spec 13, C5 to C9: replaces the whole matrix of a relation (bom.edit). A pair that is not listed is incompatible.</summary>
public sealed record SetImpactCompatibilityCommand(Guid Id, IReadOnlyList<VersionPair> Pairs, uint ExpectedVersion) : ICommand<NodeImpactResponse>;
