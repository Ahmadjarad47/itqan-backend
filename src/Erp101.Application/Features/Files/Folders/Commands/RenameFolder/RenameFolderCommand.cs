using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Folders.Common;

namespace Erp101.Application.Features.Files.Folders.Commands.RenameFolder;

/// <summary>D1: a new name; <paramref name="ExpectedVersion"/> is the If-Match.</summary>
public sealed record RenameFolderCommand(Guid Id, string Name, uint ExpectedVersion) : ICommand<FolderResponse>;
