namespace Erp101.Application.Features.Production.Lines.Queries.GetLines;

public sealed record LineListItem(Guid Id, string Code, string Name, int WorkstationCount, uint Version);
