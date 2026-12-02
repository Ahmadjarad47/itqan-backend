using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;

namespace Erp101.Application.Features.Bom.Versioning.Commands.CreateNodeVersion;

/// <summary>
/// Spec 13, C1 and C7: a new version of a variable component (bom.edit). It must come with the versions of every related variable
/// component it goes with, and both are saved together.
/// </summary>
public sealed record CreateNodeVersionCommand(
    Guid NodeId, string Description, Guid? MaterialId, IReadOnlyList<RelatedCompatibility>? Compatibility) : ICommand<NodeVersionResponse>;
