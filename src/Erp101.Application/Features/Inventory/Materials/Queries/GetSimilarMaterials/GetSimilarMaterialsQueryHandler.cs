using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetSimilarMaterials;

/// <summary>Arabic-aware matching runs in memory over names and notes (the same rules as the front end).</summary>
internal sealed class GetSimilarMaterialsQueryHandler(IApplicationDbContext db) : IQueryHandler<GetSimilarMaterialsQuery, IReadOnlyList<SimilarMaterial>>
{
    private const decimal Threshold = 0.5m;
    private const int Limit = 10;

    public async ValueTask<Result<IReadOnlyList<SimilarMaterial>>> Handle(GetSimilarMaterialsQuery query, CancellationToken cancellationToken)
    {
        var cards = await db.Materials.AsNoTracking().Select(m => new { m.Id, m.Code, m.Name, m.Notes }).ToListAsync(cancellationToken);
        return cards
            .Select(m => new SimilarMaterial(m.Id, m.Code, m.Name, Math.Round(TextMatching.Score(query.Text, m.Name, m.Notes), 2)))
            .Where(m => m.Score >= Threshold)
            .OrderByDescending(m => m.Score)
            .ThenBy(m => m.Code)
            .Take(Limit)
            .ToList();
    }
}
