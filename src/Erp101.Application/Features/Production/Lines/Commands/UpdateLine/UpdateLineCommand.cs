using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Lines.Common;

namespace Erp101.Application.Features.Production.Lines.Commands.UpdateLine;

public sealed record UpdateLineCommand(Guid Id, string Code, string Name, uint ExpectedVersion) : ICommand<LineResponse>;
