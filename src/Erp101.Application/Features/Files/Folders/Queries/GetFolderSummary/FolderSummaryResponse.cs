namespace Erp101.Application.Features.Files.Folders.Queries.GetFolderSummary;

/// <summary>The top-level counts of one component's own folders and files.</summary>
public sealed record FolderSummaryResponse(Guid OwnerId, int FolderCount, int FileCount);
