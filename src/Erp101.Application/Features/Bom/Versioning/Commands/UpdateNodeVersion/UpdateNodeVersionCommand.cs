using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;

namespace Erp101.Application.Features.Bom.Versioning.Commands.UpdateNodeVersion;

/// <summary>Spec 13: edits a version, or retires / restores it (C3). A retired version no longer counts for the choice or the coverage (C6).</summary>
public sealed record UpdateNodeVersionCommand(Guid Id, string Description, Guid? MaterialId, bool Retired, uint ExpectedVersion)
    : ICommand<NodeVersionResponse>;
