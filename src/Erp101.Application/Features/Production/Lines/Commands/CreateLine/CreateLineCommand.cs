using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Lines.Common;

namespace Erp101.Application.Features.Production.Lines.Commands.CreateLine;

/// <summary>L1: the code is unique.</summary>
public sealed record CreateLineCommand(string Code, string Name) : ICommand<LineResponse>;
