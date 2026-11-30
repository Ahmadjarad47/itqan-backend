using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Overview.Notifications.Queries.GetNotifications;

/// <summary>The bell: what needs the caller, according to what they may see.</summary>
public sealed record GetNotificationsQuery : IQuery<NotificationsResponse>;
