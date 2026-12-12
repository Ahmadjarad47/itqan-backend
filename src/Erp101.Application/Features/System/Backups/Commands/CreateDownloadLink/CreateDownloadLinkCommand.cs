using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.System.Backups.Commands.CreateDownloadLink;

/// <summary>B13: a one-time link, valid 60 seconds, for a ready backup.</summary>
public sealed record CreateDownloadLinkCommand(Guid Id) : ICommand<BackupDownloadLink>;
