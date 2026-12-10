namespace Erp101.Api.Endpoints.Files.Folders.CreateFolder;

public sealed record CreateFolderRequest(string OwnerType, Guid OwnerId, Guid? ParentId, string Name);
