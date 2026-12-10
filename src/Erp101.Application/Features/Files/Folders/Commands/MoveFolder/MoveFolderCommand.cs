using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Folders.Common;

namespace Erp101.Application.Features.Files.Folders.Commands.MoveFolder;

/// <summary>D3: moves a folder with everything in it under <paramref name="ParentId"/> (null = top level), inside the same component.</summary>
public sealed record MoveFolderCommand(Guid Id, Guid? ParentId, uint ExpectedVersion) : ICommand<FolderResponse>;
