using Erp101.Domain.Tasks;
using FluentValidation;

namespace Erp101.Application.Features.Tasks.Chat.Commands.PostTaskMessage;

internal sealed class PostTaskMessageCommandValidator : AbstractValidator<PostTaskMessageCommand>
{
    public PostTaskMessageCommandValidator() =>
        RuleFor(c => c.Text).NotEmpty().WithMessage("اكتب نص الرسالة.").MaximumLength(TaskMessage.TextMaxLength);
}
