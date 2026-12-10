namespace Erp101.Application.Features.Files.Attachments.Commands.StartOfficeSession;

/// <summary>O1: what the browser needs to open the editor: where the document server is, the signed config, and its token.</summary>
public sealed record OfficeSessionResponse(string DocumentServerUrl, IReadOnlyDictionary<string, object?> Config, string Token);
