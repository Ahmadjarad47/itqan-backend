using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.People.Auth.Commands.Logout;

internal sealed class LogoutCommandHandler(ITokenService tokens) : ICommandHandler<LogoutCommand>
{
    public async ValueTask<Result> Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(command.RefreshToken))
        {
            await tokens.RevokeAsync(command.RefreshToken, cancellationToken);
        }

        return Result.Success();
    }
}
