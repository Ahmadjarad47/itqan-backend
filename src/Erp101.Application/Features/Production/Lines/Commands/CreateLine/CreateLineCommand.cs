using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Lines.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Lines.Commands.CreateLine;

/// <summary>L1: the code is unique; a blank <paramref name="Code"/> is generated (LINE-001). The name is unique too.</summary>
public sealed record CreateLineCommand(string? Code, string Name, LineKind Kind = LineKind.Internal) : ICommand<LineResponse>;
