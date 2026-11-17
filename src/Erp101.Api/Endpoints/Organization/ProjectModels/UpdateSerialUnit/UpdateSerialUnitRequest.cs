using Erp101.Domain.Organization;

namespace Erp101.Api.Endpoints.Organization.ProjectModels.UpdateSerialUnit;

public sealed record UpdateSerialUnitRequest(SerialUnitStatus Status, string Note);
