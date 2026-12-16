using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.StationOperations.Commands.CopyStationOperations;

internal sealed class CopyStationOperationsCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CopyStationOperationsCommand, IReadOnlyList<StationOperationResponse>>
{
    public async ValueTask<Result<IReadOnlyList<StationOperationResponse>>> Handle(CopyStationOperationsCommand command, CancellationToken cancellationToken)
    {
        if (!await db.Workstations.AnyAsync(w => w.Id == command.WorkstationId, cancellationToken))
        {
            return StationOperationErrors.WorkstationNotFound;
        }

        var ids = command.OperationIds.Distinct().ToList();
        var sources = await StationOperationReader.Query(db, o => ids.Contains(o.Id)).ToListAsync(cancellationToken); // by station code, then order
        if (sources.Count != ids.Count)
        {
            return StationOperationErrors.NotFound;
        }

        // A name the station already has (or an earlier source of this copy has) is skipped, not an error.
        var taken = (await db.StationOperations.AsNoTracking().Where(o => o.WorkstationId == command.WorkstationId).Select(o => o.Name).ToListAsync(cancellationToken))
            .Select(n => n.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var fresh = sources.Where(source => taken.Add(source.Name.Trim())).ToList();
        if (fresh.Count == 0)
        {
            return new List<StationOperationResponse>();
        }

        var order = await StationOperationReader.NextOrderAsync(db, command.WorkstationId, cancellationToken);
        var copies = fresh
            .Select((source, index) => StationOperation.Create(command.WorkstationId, order + index, source.Name, source.SetupMinutes, source.RunMinutesPerUnit))
            .ToList();
        db.StationOperations.AddRange(copies);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var copyIds = copies.Select(c => c.Id).ToList();
        return await StationOperationReader.Query(db, o => copyIds.Contains(o.Id)).ToListAsync(cancellationToken);
    }
}
