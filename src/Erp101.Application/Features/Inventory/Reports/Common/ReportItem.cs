using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Inventory.Reports.Common;

/// <summary>The card columns every report row starts with.</summary>
public sealed record ReportItem(Guid MaterialId, string Code, string Name, UnitOfMeasure Unit);
