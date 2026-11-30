using System.Globalization;
using Erp101.Application.Abstractions.Data;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>RFQ-YYYY-NNN (T5) and PO-YYYY-NNN (T15).</summary>
internal static class ProcurementNumbers
{
    public static Task<string> NextRfqAsync(INumberSequence sequence, int year, CancellationToken cancellationToken) =>
        NextAsync(sequence, "RFQ", year, cancellationToken);

    public static Task<string> NextOrderAsync(INumberSequence sequence, int year, CancellationToken cancellationToken) =>
        NextAsync(sequence, "PO", year, cancellationToken);

    private static async Task<string> NextAsync(INumberSequence sequence, string kind, int year, CancellationToken cancellationToken)
    {
        var number = await sequence.NextAsync($"{kind}-{year}", cancellationToken);
        return string.Create(CultureInfo.InvariantCulture, $"{kind}-{year}-{number:D3}");
    }
}
