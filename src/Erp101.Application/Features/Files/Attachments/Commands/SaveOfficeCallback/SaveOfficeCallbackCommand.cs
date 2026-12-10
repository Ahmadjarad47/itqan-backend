using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Files.Attachments.Commands.SaveOfficeCallback;

/// <summary>O2: the document server's save callback. <paramref name="Token"/> is the link token; the two others carry the OnlyOffice signature.</summary>
public sealed record SaveOfficeCallbackCommand(Guid Id, string? Token, string? BodyToken, string? AuthorizationHeader) : ICommand;
