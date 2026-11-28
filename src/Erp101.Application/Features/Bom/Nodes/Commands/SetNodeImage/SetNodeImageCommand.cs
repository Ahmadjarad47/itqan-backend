using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;

namespace Erp101.Application.Features.Bom.Nodes.Commands.SetNodeImage;

/// <summary>
/// Spec 10, I1 to I4, I9: sets or replaces the component's picture (bom.edit). The bytes go to object storage first; then, in one save, the
/// new attachment row is added, the node points to it and the previous picture's row is removed (its object goes after the commit).
/// </summary>
public sealed record SetNodeImageCommand(Guid Id, string FileName, string ContentType, long Size, Stream Content, uint ExpectedVersion)
    : ICommand<BomNodeResponse>;
