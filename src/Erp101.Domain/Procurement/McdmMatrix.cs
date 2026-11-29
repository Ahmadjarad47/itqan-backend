using Erp101.Domain.Common;

namespace Erp101.Domain.Procurement;

/// <summary>
/// The decision matrix of a request (R8): weighted criteria and, per quote, a 0 to 10 score for each criterion.
/// Always read and written whole (stored as one jsonb value).
/// </summary>
public sealed record McdmMatrix(IReadOnlyList<McdmCriterion> Criteria, IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, int>> Scores)
{
    public const int MaxScore = 10;
    public const int MaxCriteria = 12;
    public const decimal MaxWeight = 1000;

    /// <summary>Price 35, quality 30, delivery time 20, supplier reliability 15; no scores yet.</summary>
    public static McdmMatrix Default { get; } = new(
        [
            new McdmCriterion("price", "السعر", 35),
            new McdmCriterion("quality", "الجودة", 30),
            new McdmCriterion("delivery", "مدة التوريد", 20),
            new McdmCriterion("reliability", "موثوقية المورد", 15),
        ],
        new Dictionary<Guid, IReadOnlyDictionary<string, int>>());

    /// <summary>Score = Σ(weight × score/10) / Σweights × 100, ranked best first. A missing score counts as 0.</summary>
    public IReadOnlyList<McdmScore> Evaluate(IEnumerable<Guid> quoteIds)
    {
        // Weights saved before there was a maximum are cut to it, so an old row cannot overflow every read.
        var totalWeight = Criteria.Sum(c => Capped(c.Weight));
        if (totalWeight <= 0)
        {
            totalWeight = 1;
        }

        var scored = quoteIds
            .Select(id =>
            {
                var row = Scores.GetValueOrDefault(id);
                var weighted = Criteria.Sum(c => Capped(c.Weight) * ((row?.GetValueOrDefault(c.Id) ?? 0) / (decimal)MaxScore));
                return (QuoteId: id, Score: Math.Round(weighted / totalWeight * 100, 2));
            })
            .ToList();

        return [.. scored.Select(s => new McdmScore(s.QuoteId, s.Score, 1 + scored.Count(o => o.Score > s.Score)))];
    }

    private static decimal Capped(decimal weight) => Math.Clamp(weight, 0, MaxWeight);

    /// <summary>R8: at least one criterion, unique ids, weights above zero, integer scores 0 to 10 for known quotes and criteria.</summary>
    public Result Validate(IReadOnlySet<Guid> quoteIds)
    {
        if (Criteria.Count is 0 or > MaxCriteria)
        {
            return PurchaseErrors.McdmInvalid($"عدد المعايير بين 1 و {MaxCriteria}.");
        }

        if (Criteria.Any(c => string.IsNullOrWhiteSpace(c.Id) || string.IsNullOrWhiteSpace(c.Name)
                || c.Id.Length > McdmCriterion.IdMaxLength || c.Name.Length > McdmCriterion.NameMaxLength))
        {
            return PurchaseErrors.McdmInvalid("لكل معيار رمز واسم.");
        }

        if (Criteria.Select(c => c.Id).Distinct().Count() != Criteria.Count)
        {
            return PurchaseErrors.McdmInvalid("رموز المعايير يجب أن تكون فريدة.");
        }

        if (Criteria.Any(c => c.Weight is <= 0 or > MaxWeight))
        {
            return PurchaseErrors.McdmInvalid($"وزن كل معيار أكبر من صفر وحتى {MaxWeight}.");
        }

        var known = Criteria.Select(c => c.Id).ToHashSet();
        foreach (var (quoteId, row) in Scores)
        {
            if (!quoteIds.Contains(quoteId))
            {
                return PurchaseErrors.McdmInvalid("التقييم يشير إلى عرض غير موجود في الطلب.");
            }

            foreach (var (criterionId, score) in row)
            {
                if (!known.Contains(criterionId))
                {
                    return PurchaseErrors.McdmInvalid("التقييم يشير إلى معيار غير موجود.");
                }

                if (score is < 0 or > MaxScore)
                {
                    return PurchaseErrors.McdmInvalid($"الدرجة بين 0 و {MaxScore}.");
                }
            }
        }

        return Result.Success();
    }
}
