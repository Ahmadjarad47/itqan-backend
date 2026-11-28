using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Bom.Nodes.Queries.GetNodeImage;

/// <summary>
/// Spec 10, I8: the component's picture. <paramref name="CachedImageIds"/> are the picture ids the client already holds (its
/// <c>If-None-Match</c>); when the current one is among them the answer has no content and the store is not read.
/// </summary>
public sealed record GetNodeImageQuery(Guid NodeId, IReadOnlyCollection<Guid> CachedImageIds) : IQuery<NodeImage>;
