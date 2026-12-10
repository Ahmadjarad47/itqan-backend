using FluentValidation;

namespace Erp101.Application.Features.Files.Folders.Commands.CreateFolder;

internal sealed class CreateFolderCommandValidator : AbstractValidator<CreateFolderCommand>
{
    public CreateFolderCommandValidator() => RuleFor(c => c.OwnerId).NotEmpty().WithMessage("المكوّن مطلوب.");
}
