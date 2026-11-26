using System.ComponentModel.DataAnnotations;
using Erp101.Domain.Procurement;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Suppliers.Common;

/// <summary>Field rules shared by the create and update validators.</summary>
internal static class SupplierRules
{
    public static IRuleBuilderOptions<T, string> SupplierName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("أدخل اسم المورد.").MaximumLength(Supplier.NameMaxLength);

    public static IRuleBuilderOptions<T, string> SupplierCategory<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Supplier.CategoryMaxLength);

    public static IRuleBuilderOptions<T, int> SupplierRating<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1, 5).WithMessage("التقييم من 1 إلى 5.");

    public static IRuleBuilderOptions<T, string> ContactPerson<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Supplier.ContactPersonMaxLength);

    public static IRuleBuilderOptions<T, string> SupplierPhone<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Supplier.PhoneMaxLength);

    public static IRuleBuilderOptions<T, string> SupplierEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Supplier.EmailMaxLength)
            .Must(email => string.IsNullOrWhiteSpace(email) || new EmailAddressAttribute().IsValid(email.Trim()))
            .WithMessage("البريد الإلكتروني غير صالح.");

    public static IRuleBuilderOptions<T, string> City<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Supplier.CityMaxLength);
}
