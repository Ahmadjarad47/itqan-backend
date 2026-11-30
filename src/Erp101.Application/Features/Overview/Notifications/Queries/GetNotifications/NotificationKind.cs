namespace Erp101.Application.Features.Overview.Notifications.Queries.GetNotifications;

/// <summary>In the order the bell shows them. <c>ChatMine</c> is a task assigned to the caller, <c>ChatManaged</c> one they created.</summary>
public enum NotificationKind
{
    TaskNew,
    ChatMine,
    ChatManaged,
    TaskRejected,
    PurchaseQuality,
    PurchaseLate,
    OperationLate,
    StockLow,
}
