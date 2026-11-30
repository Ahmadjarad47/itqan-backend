using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboard;

/// <summary>The main dashboard, counted over everything stored.</summary>
public sealed record GetDashboardQuery : IQuery<DashboardResponse>;
