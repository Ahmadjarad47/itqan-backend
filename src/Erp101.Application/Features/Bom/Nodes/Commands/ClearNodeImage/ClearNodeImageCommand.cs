using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;

namespace Erp101.Application.Features.Bom.Nodes.Commands.ClearNodeImage;

/// <summary>Spec 10, I5: removes the component's picture (bom.edit): the pointer, the row and (after the commit) the stored object.</summary>
public sealed record ClearNodeImageCommand(Guid Id, uint ExpectedVersion) : ICommand<BomNodeResponse>;
