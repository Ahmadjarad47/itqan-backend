using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.SetRequisitionStatus;

/// <summary>Q3, Q4. Delivered is reached by issuing the requisition, not here.</summary>
public sealed record SetRequisitionStatusCommand(Guid Id, RequisitionStatus Status, uint ExpectedVersion) : ICommand<RequisitionResponse>;
