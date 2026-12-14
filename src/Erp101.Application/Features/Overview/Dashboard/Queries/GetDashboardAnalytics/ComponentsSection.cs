namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary><c>Total</c> counts every component; <c>Make</c>, <c>Buy</c>, <c>Assemble</c> and <c>Undecided</c> leave the roots out.</summary>
public sealed record ComponentsSection(int Total, int Make, int Buy, int Undecided, int Assemble);
