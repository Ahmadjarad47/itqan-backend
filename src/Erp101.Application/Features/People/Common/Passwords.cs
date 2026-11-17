using Erp101.Domain.Common;
using Erp101.Domain.People;
using FluentValidation;
using Microsoft.AspNetCore.Identity;

namespace Erp101.Application.Features.People.Common;

/// <summary>
/// Password policy (spec §5): at least 8 characters, with a letter and a digit.
/// Checked by FluentValidation for an Arabic message, then by Identity's own validators.
/// </summary>
internal static class Passwords
{
    public const int MinLength = 8;

    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) => rule
        .NotEmpty()
        .MinimumLength(MinLength).WithMessage($"كلمة السر يجب أن تكون {MinLength} أحرف على الأقل.")
        .MaximumLength(128)
        .Matches(@"\p{L}").WithMessage("كلمة السر يجب أن تحتوي على حرف واحد على الأقل.")
        .Matches(@"\d").WithMessage("كلمة السر يجب أن تحتوي على رقم واحد على الأقل.");

    /// <summary>Hashes a new password after Identity's validators, and rotates the security stamp (old tokens stop working).</summary>
    public static async Task<Result> SetAsync(UserManager<Employee> users, Employee employee, string password)
    {
        foreach (var validator in users.PasswordValidators)
        {
            var check = await validator.ValidateAsync(users, employee, password);
            if (!check.Succeeded)
            {
                return AuthErrors.WeakPassword("كلمة السر لا تحقق شروط الأمان: 8 أحرف على الأقل مع حرف ورقم.");
            }
        }

        employee.PasswordHash = users.PasswordHasher.HashPassword(employee, password);
        employee.SecurityStamp = Guid.NewGuid().ToString("N");
        return Result.Success();
    }
}
