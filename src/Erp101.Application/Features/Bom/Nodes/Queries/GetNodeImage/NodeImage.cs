namespace Erp101.Application.Features.Bom.Nodes.Queries.GetNodeImage;

/// <summary>The picture of a component; <see cref="Content"/> is null when the client's cached copy is current. The caller disposes the stream.</summary>
public sealed record NodeImage(Guid ImageId, string ContentType, long Size, Stream? Content);
