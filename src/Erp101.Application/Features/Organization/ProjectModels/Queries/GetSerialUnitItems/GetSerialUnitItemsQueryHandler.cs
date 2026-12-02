using System.Globalization;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.ProjectModels.Queries.GetSerialUnitItems;

internal sealed class GetSerialUnitItemsQueryHandler(IApplicationDbContext db) : IQueryHandler<GetSerialUnitItemsQuery, SerialUnitItemsResponse>
{
    public async ValueTask<Result<SerialUnitItemsResponse>> Handle(GetSerialUnitItemsQuery query, CancellationToken cancellationToken)
    {
        var model = await db.ProjectModels.AsNoTracking()
            .Include(m => m.Items)
            .Include(m => m.Units)
            .SingleOrDefaultAsync(m => m.Units.Any(u => u.Id == query.UnitId), cancellationToken);
        var unit = model?.Units.SingleOrDefault(u => u.Id == query.UnitId);
        if (model is null || unit is null)
        {
            return ProjectModelErrors.UnitNotFound;
        }

        // A model made from a configuration has its own frozen tree; one made by hand reads the live tree (no versions).
        var parts = model.Items.Count > 0
            ? model.Items.Select(i => (i.NodeCode, i.NodeName, i.Quantity, i.Unit, i.VersionNumber)).ToList()
            : (await db.BomNodes.AsNoTracking().Where(n => n.ProjectId == model.ProjectId).ToListAsync(cancellationToken))
                .Select(n => (n.Code, n.Name, n.Quantity, n.Unit, (int?)null)).ToList();

        IReadOnlyList<SerialUnitPartResponse> list =
        [
            .. parts.OrderBy(p => p.Item1, CodeComparer.Instance).Select(p => new SerialUnitPartResponse(
                p.Item1,
                p.Item2,
                p.Item3,
                p.Item4,
                p.Item5,
                p.Item5 is { } version
                    ? string.Create(CultureInfo.InvariantCulture, $"{NodeVersion.CodeOf(p.Item1, version)}_{unit.Number}")
                    : string.Create(CultureInfo.InvariantCulture, $"{p.Item1}_{unit.Number}"))),
        ];
        return new SerialUnitItemsResponse(unit.Id, unit.Serial, unit.Number, model.Code, list);
    }
}
