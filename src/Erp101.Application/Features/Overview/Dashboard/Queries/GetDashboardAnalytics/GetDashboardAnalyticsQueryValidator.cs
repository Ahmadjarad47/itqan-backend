using FluentValidation;

namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

internal sealed class GetDashboardAnalyticsQueryValidator : AbstractValidator<GetDashboardAnalyticsQuery>
{
    public GetDashboardAnalyticsQueryValidator() =>
        RuleFor(q => q.RangeDays)
            .Must(r => GetDashboardAnalyticsQuery.Ranges.Contains(r))
            .WithErrorCode("Dashboard.InvalidRange")
            .WithMessage("الفترة يجب أن تكون 7 أو 30 أو 90 يوماً.");
}
