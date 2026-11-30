using Erp101.Domain.Procurement;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>Field rules shared by the purchase validators.</summary>
internal static class PurchaseRules
{
    public static IRuleBuilderOptions<T, string> PurchaseTitle<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("أدخل عنوان الطلب.").MaximumLength(PurchaseRequest.TitleMaxLength);

    public static IRuleBuilderOptions<T, decimal> PurchaseQuantity<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThan(0).WithMessage("الكمية يجب أن تكون أكبر من صفر.").LessThanOrEqualTo(99_999_999m);

    public static IRuleBuilderOptions<T, string?> ContactNote<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(SupplierContact.NoteMaxLength);

    /// <summary>Quote amounts and texts: prices and lead time are not negative.</summary>
    public static void ValidQuote<T>(this IRuleBuilder<T, PurchaseQuoteInput> rule) =>
        rule.NotNull().ChildRules(quote =>
        {
            quote.RuleFor(q => q.UnitPrice).GreaterThanOrEqualTo(0).WithMessage("سعر الوحدة لا يمكن أن يكون سالباً.").LessThanOrEqualTo(999_999_999m);
            quote.RuleFor(q => q.ShippingCost).GreaterThanOrEqualTo(0).WithMessage("تكلفة الشحن لا يمكن أن تكون سالبة.").LessThanOrEqualTo(999_999_999m);
            quote.RuleFor(q => q.LeadTimeDays).InclusiveBetween(0, 3650).WithMessage("مدة التوريد بالأيام (0 إلى 3650).");
            quote.RuleFor(q => q.Channel).IsInEnum();
            quote.RuleFor(q => q.OfferedQuantity!.Value).PurchaseQuantity().When(q => q.OfferedQuantity is not null);
            quote.RuleFor(q => q.PaymentTerms).MaximumLength(SupplierQuote.TermsMaxLength);
            quote.RuleFor(q => q.Warranty).MaximumLength(SupplierQuote.TermsMaxLength);
            quote.RuleFor(q => q.Note).MaximumLength(SupplierQuote.NoteMaxLength);
        });
}
