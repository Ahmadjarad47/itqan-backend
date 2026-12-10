using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Folders.Common;
using Erp101.Domain.Files;

namespace Erp101.Application.Features.Files.Folders.Queries.GetFolders;

/// <summary>Every folder of a component as a flat list, by name, with the number of direct sub-folders and files.</summary>
public sealed record GetFoldersQuery(AttachmentOwnerType OwnerType, Guid OwnerId) : IQuery<IReadOnlyList<FolderResponse>>;
