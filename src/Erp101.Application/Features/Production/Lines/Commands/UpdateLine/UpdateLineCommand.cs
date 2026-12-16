using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Lines.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Lines.Commands.UpdateLine;

/// <summary>A blank <paramref name="Code"/> keeps the line's own code; an omitted <paramref name="Kind"/> keeps its kind.</summary>
public sealed record UpdateLineCommand(Guid Id, string? Code, string Name, uint ExpectedVersion, LineKind? Kind = null) : ICommand<LineResponse>;
