using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;

namespace Erp101.Application.Features.Bom.Versioning.Commands.SetCurrentVersion;

/// <summary>Spec 19, K1, K3: the component's current version, one of its own active versions (bom.edit).</summary>
public sealed record SetCurrentVersionCommand(Guid Id, Guid VersionId, uint ExpectedVersion) : ICommand<BomNodeResponse>;
