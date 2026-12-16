using Erp101.Domain.Production;

namespace Erp101.Api.Endpoints.Production.Lines.CreateLine;

/// <summary>Code is optional (blank = generated LINE-001). Kind is sent as text: internal, external (default internal).</summary>
public sealed record CreateLineRequest(string? Code, string Name, LineKind Kind = LineKind.Internal);
