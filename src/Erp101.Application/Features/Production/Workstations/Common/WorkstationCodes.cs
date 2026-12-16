using System.Globalization;
using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Workstations.Common;

internal static class WorkstationCodes
{
    /// <summary>A blank code means "generate one": WS-001, WS-002 … skipping any code already taken.</summary>
    public static async Task<string> NewCodeAsync(IApplicationDbContext db, INumberSequence sequence, CancellationToken cancellationToken)
    {
        while (true)
        {
            var number = await sequence.NextAsync("WS", cancellationToken);
            var code = string.Create(CultureInfo.InvariantCulture, $"WS-{number:000}");
            if (!await db.Workstations.AnyAsync(w => w.Code == code, cancellationToken))
            {
                return code;
            }
        }
    }
}
