using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Backups;

namespace Erp101.Application.Features.System.Backups.Queries.GetBackupById;

/// <summary>One backup; the screen polls it while it is running.</summary>
public sealed record GetBackupByIdQuery(Guid Id) : IQuery<BackupManifest>;
