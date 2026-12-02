using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Organization.ProjectModels.Queries.GetSerialUnitItems;

/// <summary>The parts of a serial unit with their codes (spec 13, C16): computed from the model's frozen tree and the unit's number (projects.view).</summary>
public sealed record GetSerialUnitItemsQuery(Guid UnitId) : IQuery<SerialUnitItemsResponse>;
