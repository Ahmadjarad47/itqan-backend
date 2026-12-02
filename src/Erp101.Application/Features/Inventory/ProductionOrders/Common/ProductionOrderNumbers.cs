using System.Globalization;
using Erp101.Application.Abstractions.Data;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>WO-YYYY-NNN (spec 13).</summary>
internal static class ProductionOrderNumbers
{
    public static async Task<string> NextAsync(INumberSequence sequence, int year, CancellationToken cancellationToken)
    {
        var number = await sequence.NextAsync($"WO-{year}", cancellationToken);
        return string.Create(CultureInfo.InvariantCulture, $"WO-{year}-{number:D3}");
    }
}
