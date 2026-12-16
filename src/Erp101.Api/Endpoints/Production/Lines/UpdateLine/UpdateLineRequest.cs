using Erp101.Domain.Production;

namespace Erp101.Api.Endpoints.Production.Lines.UpdateLine;

/// <summary>Code is optional (blank = keep). Kind is sent as text: internal, external (omitted = keep).</summary>
public sealed record UpdateLineRequest(string? Code, string Name, LineKind? Kind = null);
