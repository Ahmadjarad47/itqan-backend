using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Files.Folders.Commands.DeleteFolder;

/// <summary>D4: removes the folder, its sub-folders and all their files; the stored objects go after the save commits (A6).</summary>
public sealed record DeleteFolderCommand(Guid Id, uint ExpectedVersion) : ICommand;
