using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;

namespace Erp101.Application.Features.Files.Attachments.Commands.MoveAttachment;

/// <summary>D2, D3: moves a component file into <paramref name="FolderId"/> (null = the top level) of the same component.</summary>
public sealed record MoveAttachmentCommand(Guid Id, Guid? FolderId, uint ExpectedVersion) : ICommand<AttachmentResponse>;
