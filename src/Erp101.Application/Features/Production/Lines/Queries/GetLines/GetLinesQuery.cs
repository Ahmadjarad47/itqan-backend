using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Production.Lines.Queries.GetLines;

/// <summary>All production lines by code, with how many stations each has.</summary>
public sealed record GetLinesQuery : IQuery<IReadOnlyList<LineListItem>>;
