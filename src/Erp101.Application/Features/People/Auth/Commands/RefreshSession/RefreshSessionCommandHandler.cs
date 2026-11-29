using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Auth.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Auth.Commands.RefreshSession;

internal sealed class RefreshSessionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, ITokenService tokens, IAccessService access)
    : ICommandHandler<RefreshSessionCommand, SessionResult>
{
    public async ValueTask<Result<SessionResult>> Handle(RefreshSessionCommand command, CancellationToken cancellationToken)
    {
        // Using up the old token and issuing its successor commit together: a second request with the same token either
        // loses the row or sees both, so it can never revoke everything while a successor is still on its way.
        var session = await unitOfWork.InTransactionAsync(token => RotateAsync(command.RefreshToken, token), cancellationToken);
        if (session.IsFailure && await tokens.EndSessionsIfReusedAsync(command.RefreshToken, CancellationToken.None) is { } employeeId)
        {
            await access.InvalidateAsync(employeeId, CancellationToken.None);
        }

        return session;
    }

    private async Task<Result<SessionResult>> RotateAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var redeemed = await tokens.RedeemAsync(refreshToken, cancellationToken);
        if (redeemed.IsFailure)
        {
            return redeemed.Error;
        }

        var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == redeemed.Value.EmployeeId, cancellationToken);
        if (employee is null || !employee.IsActive || employee.SecurityStamp != redeemed.Value.SecurityStamp)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        return new SessionResult(await tokens.IssueAsync(employee, cancellationToken, redeemed.Value.FamilyId), employee.MustChangePassword);
    }
}
