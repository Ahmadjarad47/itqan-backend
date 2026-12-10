using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.FileTypes.Common;

namespace Erp101.Application.Features.Files.FileTypes.Queries.GetFileTypes;

/// <summary>The allowed extensions of every kind except the picture, in kind order.</summary>
public sealed record GetFileTypesQuery : IQuery<IReadOnlyList<FileTypeResponse>>;
