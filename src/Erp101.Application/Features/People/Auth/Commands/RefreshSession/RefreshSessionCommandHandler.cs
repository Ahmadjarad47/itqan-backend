using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Auth.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Auth.Commands.RefreshSession;

internal sealed class RefreshSessionCommandHandler(IApplicationDbContext db, ITokenService tokens)
    : ICommandHandler<RefreshSessionCommand, SessionResult>
{
    public async ValueTask<Result<SessionResult>> Handle(RefreshSessionCommand command, CancellationToken cancellationToken)
    {
        var redeemed = await tokens.RedeemAsync(command.RefreshToken, cancellationToken);
        if (redeemed.IsFailure)
        {
            return redeemed.Error;
        }

        var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == redeemed.Value, cancellationToken);
        if (employee is null || !employee.IsActive)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        return new SessionResult(await tokens.IssueAsync(employee, cancellationToken), employee.MustChangePassword);
    }
}
