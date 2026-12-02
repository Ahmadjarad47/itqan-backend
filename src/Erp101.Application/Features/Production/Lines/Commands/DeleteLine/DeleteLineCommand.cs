using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Production.Lines.Commands.DeleteLine;

public sealed record DeleteLineCommand(Guid Id, uint ExpectedVersion) : ICommand;
