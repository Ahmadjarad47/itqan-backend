using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.FileTypes.Common;
using Erp101.Domain.Files;

namespace Erp101.Application.Features.Files.FileTypes.Commands.UpdateFileType;

/// <summary><paramref name="ExpectedVersion"/> comes from If-Match.</summary>
public sealed record UpdateFileTypeCommand(AttachmentKind Kind, IReadOnlyList<string> Extensions, uint ExpectedVersion) : ICommand<FileTypeResponse>;
