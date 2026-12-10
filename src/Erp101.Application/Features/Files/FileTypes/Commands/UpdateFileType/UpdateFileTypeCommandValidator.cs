using FluentValidation;

namespace Erp101.Application.Features.Files.FileTypes.Commands.UpdateFileType;

/// <summary>Only the shape; the extension rules (F1, F2) live in the domain and give their own codes.</summary>
internal sealed class UpdateFileTypeCommandValidator : AbstractValidator<UpdateFileTypeCommand>
{
    public UpdateFileTypeCommandValidator()
    {
        RuleFor(c => c.Extensions).NotNull();
    }
}
