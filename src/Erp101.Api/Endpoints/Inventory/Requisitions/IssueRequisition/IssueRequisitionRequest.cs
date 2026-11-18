using Erp101.Application.Features.Inventory.Requisitions.Commands.IssueRequisition;

namespace Erp101.Api.Endpoints.Inventory.Requisitions.IssueRequisition;

public sealed record IssueRequisitionRequest(DateOnly Date, IReadOnlyList<IssueLine> Lines);
