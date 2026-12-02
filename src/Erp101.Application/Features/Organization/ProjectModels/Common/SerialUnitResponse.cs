using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.ProjectModels.Common;

public sealed record SerialUnitResponse(Guid Id, string Serial, int Number, SerialUnitStatus Status, string Note, Guid? ProductionOrderId = null);
