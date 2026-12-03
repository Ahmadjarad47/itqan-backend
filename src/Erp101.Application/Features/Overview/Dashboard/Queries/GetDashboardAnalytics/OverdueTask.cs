using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

public sealed record OverdueTask(Guid Id, string Number, string Title, WorkTaskStatus Status, DateOnly EndDate, int DaysLate);
