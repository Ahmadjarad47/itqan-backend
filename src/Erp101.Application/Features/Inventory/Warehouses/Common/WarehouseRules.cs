using Erp101.Domain.Inventory;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Warehouses.Common;

/// <summary>Field rules shared by the warehouse validators.</summary>
internal static class WarehouseRules
{
    public static IRuleBuilderOptions<T, string> WarehouseCode<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Warehouse.CodeMaxLength);

    public static IRuleBuilderOptions<T, string> WarehouseName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Warehouse.NameMaxLength);

    public static IRuleBuilderOptions<T, string> Address<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Warehouse.AddressMaxLength);

    public static IRuleBuilderOptions<T, string> Phones<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Warehouse.PhonesMaxLength);

    public static IRuleBuilderOptions<T, string?> ShelfCode<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(Shelf.CodeMaxLength);

    public static IRuleBuilderOptions<T, string?> ShelfName<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(Shelf.NameMaxLength);
}
