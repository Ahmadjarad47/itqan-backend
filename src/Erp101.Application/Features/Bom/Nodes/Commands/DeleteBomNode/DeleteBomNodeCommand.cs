using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Bom.Nodes.Commands.DeleteBomNode;

/// <summary>B3: the component goes with everything below it. B2: never the root.</summary>
public sealed record DeleteBomNodeCommand(Guid Id, uint ExpectedVersion) : ICommand<DeleteBomNodeResponse>;
