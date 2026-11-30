namespace Erp101.Application.Features.Overview.Notifications.Queries.GetNotifications;

/// <summary><c>Total</c> counts every alert; <c>Items</c> holds only the first of each kind.</summary>
public sealed record NotificationsResponse(int Total, IReadOnlyList<Notification> Items);
