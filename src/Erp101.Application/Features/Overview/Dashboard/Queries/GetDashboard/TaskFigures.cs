namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboard;

/// <summary>Tasks in progress, and the ones sent that their assignee has not accepted yet.</summary>
public sealed record TaskFigures(int Active, int Pending);
