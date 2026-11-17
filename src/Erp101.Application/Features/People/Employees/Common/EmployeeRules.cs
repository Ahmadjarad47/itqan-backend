using Erp101.Domain.People;
using FluentValidation;

namespace Erp101.Application.Features.People.Employees.Common;

/// <summary>Field rules shared by the create and update validators.</summary>
internal static class EmployeeRules
{
    public static IRuleBuilderOptions<T, string> EmployeeName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Employee.NameMaxLength);

    public static IRuleBuilderOptions<T, string> EmployeeTitle<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Employee.TitleMaxLength);

    public static IRuleBuilderOptions<T, string> EmployeeEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().EmailAddress().MaximumLength(Employee.EmailMaxLength);
}
