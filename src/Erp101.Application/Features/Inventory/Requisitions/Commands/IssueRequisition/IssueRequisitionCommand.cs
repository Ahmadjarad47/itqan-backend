using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Requisitions.Common;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.IssueRequisition;

/// <summary>
/// Q6, Q7: issues the lines (all or nothing) as issue movements numbered with the requisition, then marks it delivered.
/// Lines left out or with 0 are not issued.
/// </summary>
public sealed record IssueRequisitionCommand(Guid Id, DateOnly Date, IReadOnlyList<IssueLine> Lines, uint ExpectedVersion) : ICommand<RequisitionResponse>;
