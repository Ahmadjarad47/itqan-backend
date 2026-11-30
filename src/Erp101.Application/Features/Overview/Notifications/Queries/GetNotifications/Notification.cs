namespace Erp101.Application.Features.Overview.Notifications.Queries.GetNotifications;

/// <summary>
/// <c>Id</c> is the record the alert is about; <c>TargetId</c> the one its screen opens (the component for a late operation,
/// otherwise the same record).
/// </summary>
public sealed record Notification(NotificationKind Kind, Guid Id, Guid TargetId, string Title, string Text);
