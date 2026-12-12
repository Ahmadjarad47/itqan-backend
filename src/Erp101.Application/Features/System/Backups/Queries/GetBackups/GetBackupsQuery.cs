using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.System.Backups.Queries.GetBackups;

/// <summary>Every backup, newest first, with the free disk space (B15) and the operation running now (B2).</summary>
public sealed record GetBackupsQuery : IQuery<BackupList>;
