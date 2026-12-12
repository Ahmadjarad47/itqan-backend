using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.System.Backups.Commands.DownloadBackup;

/// <summary>B13: spends a download token (anonymous: the token is the proof) and opens the archive. It changes state, so it is a command.</summary>
public sealed record DownloadBackupCommand(string Token) : ICommand<BackupDownload>;
