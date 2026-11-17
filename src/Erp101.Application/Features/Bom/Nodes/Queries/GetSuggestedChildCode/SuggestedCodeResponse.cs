namespace Erp101.Application.Features.Bom.Nodes.Queries.GetSuggestedChildCode;

/// <summary><see cref="Level"/> is the new child's level and <see cref="LevelTitle"/> its name (for the form's subtitle).</summary>
public sealed record SuggestedCodeResponse(string Code, int Level, string LevelTitle);
