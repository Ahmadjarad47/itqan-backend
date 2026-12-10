using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Files.Folders.Queries.GetFolderSummary;

/// <summary>D10: for each component the caller may see, its top-level folder count and top-level file count (pictures are not counted).</summary>
public sealed record GetFolderSummaryQuery(IReadOnlyList<Guid> OwnerIds) : IQuery<IReadOnlyList<FolderSummaryResponse>>;
