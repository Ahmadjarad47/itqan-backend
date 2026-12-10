using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;
using Erp101.Domain.Production;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Bom.Reports.Common;

/// <summary>What the handler loaded for one branch; <see cref="CostLines"/> is null when the caller may not see costs.</summary>
internal sealed record BranchReportInput(
    string CompanyName,
    string ProjectCode,
    string ProjectName,
    int ProductionQuantity,
    BomTree Tree,
    BomNode Node,
    ILookup<Guid, RoutingOperation> Routes,
    IReadOnlyDictionary<Guid, decimal> PurchaseProgress,
    IReadOnlyCollection<PurchaseRequest> Purchases,
    IReadOnlyDictionary<Guid, string> SupplierNames,
    IReadOnlyCollection<WorkTask> Tasks,
    IReadOnlyDictionary<Guid, string> EmployeeNames,
    IReadOnlyDictionary<Guid, CostLine>? CostLines,
    DateTimeOffset Now);
