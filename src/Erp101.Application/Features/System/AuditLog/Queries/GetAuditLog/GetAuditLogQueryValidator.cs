using FluentValidation;

namespace Erp101.Application.Features.System.AuditLog.Queries.GetAuditLog;

internal sealed class GetAuditLogQueryValidator : AbstractValidator<GetAuditLogQuery>
{
    public GetAuditLogQueryValidator()
    {
        RuleFor(q => q.Search.Entity)
            .MaximumLength(128)
            .WithMessage("entity أطول من 128 حرفاً.");

        RuleFor(q => q.Search)
            .Must(s => s.From is not { } from || s.To is not { } to || from < to)
            .WithMessage("يجب أن يكون تاريخ البداية قبل تاريخ النهاية.");
    }
}
