using Erp101.Domain.Organization;
using FluentValidation;

namespace Erp101.Application.Features.Organization.ProjectModels.Common;

/// <summary>Field rules shared by the create and update validators.</summary>
internal static class ProjectModelRules
{
    public static IRuleBuilderOptions<T, string> ModelName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(ProjectModel.NameMaxLength);

    public static IRuleBuilderOptions<T, string> ModelDescription<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(ProjectModel.DescriptionMaxLength);
}
