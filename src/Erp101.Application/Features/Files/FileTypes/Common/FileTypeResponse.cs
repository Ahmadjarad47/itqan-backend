namespace Erp101.Application.Features.Files.FileTypes.Common;

/// <summary>The extensions allowed for one attachment kind. <paramref name="Kind"/> is kebab-case text (drawing2d, model3d, quality, document); <paramref name="Version"/> is the ETag of the PUT.</summary>
public sealed record FileTypeResponse(string Kind, string Label, IReadOnlyList<string> Extensions, uint Version);
