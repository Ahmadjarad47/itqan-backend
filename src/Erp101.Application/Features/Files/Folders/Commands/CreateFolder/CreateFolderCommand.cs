using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Folders.Common;
using Erp101.Domain.Files;

namespace Erp101.Application.Features.Files.Folders.Commands.CreateFolder;

/// <summary>D1: a folder in a component, under <paramref name="ParentId"/> (null = top level).</summary>
public sealed record CreateFolderCommand(AttachmentOwnerType OwnerType, Guid OwnerId, Guid? ParentId, string Name) : ICommand<FolderResponse>;
