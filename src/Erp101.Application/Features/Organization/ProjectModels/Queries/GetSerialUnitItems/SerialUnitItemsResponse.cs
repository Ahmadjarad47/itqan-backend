namespace Erp101.Application.Features.Organization.ProjectModels.Queries.GetSerialUnitItems;

public sealed record SerialUnitItemsResponse(Guid UnitId, string Serial, int Number, string ModelCode, IReadOnlyList<SerialUnitPartResponse> Parts);
