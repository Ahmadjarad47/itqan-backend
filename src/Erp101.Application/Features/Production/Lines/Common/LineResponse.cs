using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Lines.Common;

/// <summary>One production line. <paramref name="Version"/> is sent as the ETag.</summary>
public sealed record LineResponse(Guid Id, string Code, string Name, LineKind Kind, uint Version);
