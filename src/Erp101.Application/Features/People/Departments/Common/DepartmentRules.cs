using Erp101.Domain.People;
using FluentValidation;

namespace Erp101.Application.Features.People.Departments.Common;

/// <summary>Field rules shared by the create and update validators.</summary>
internal static class DepartmentRules
{
    public static IRuleBuilderOptions<T, string> DepartmentName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Department.NameMaxLength);

    public static IRuleBuilderOptions<T, string> DepartmentIcon<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Department.IconMaxLength);
}
