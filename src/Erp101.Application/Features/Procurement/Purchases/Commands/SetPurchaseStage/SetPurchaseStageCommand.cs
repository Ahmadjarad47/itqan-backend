using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseStage;

/// <summary>
/// Completes or reopens a stage (R3 order, R4 preconditions, R5 dates). A null date, start date or note keeps the stored one.
/// Skip completes a stage without its preconditions (T7).
/// Completing the purchase order stage numbers the awards that have no order yet (T15).
/// </summary>
public sealed record SetPurchaseStageCommand(
    Guid Id,
    PurchaseStageKey Key,
    bool Done,
    DateOnly? Date,
    DateOnly? StartDate,
    string? Note,
    uint ExpectedVersion,
    bool Skip = false) : ICommand<PurchaseResponse>;
