using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Lines.Queries.GetLines;

public sealed record LineListItem(Guid Id, string Code, string Name, LineKind Kind, int WorkstationCount, uint Version);
