using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Files.Attachments.Commands.StartOfficeSession;

/// <summary>O1: opens an OnlyOffice session for a file — edit mode for a caller who may change the component's files, else view.</summary>
public sealed record StartOfficeSessionCommand(Guid Id) : ICommand<OfficeSessionResponse>;
