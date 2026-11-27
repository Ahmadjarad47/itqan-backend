using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Files.Attachments.Commands.DeleteAttachment;

/// <summary>A6: removes the row, then (after the save commits) the stored object.</summary>
public sealed record DeleteAttachmentCommand(Guid Id, uint ExpectedVersion) : ICommand;
