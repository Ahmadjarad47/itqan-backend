using Erp101.Domain.Inventory;

namespace Erp101.Api.Endpoints.Inventory.Requisitions.SetRequisitionStatus;

public sealed record SetRequisitionStatusRequest(RequisitionStatus Status);
