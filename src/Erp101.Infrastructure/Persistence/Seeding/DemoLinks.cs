using Erp101.Domain.Inventory;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Demo data that ties the warehouse to the rest (spec 05b §6): requisitions (<c>warehouse.seed.ts</c>), raw material
/// inputs and consumables of operations (<c>production.seed.ts</c>) and the materials of tree components (<c>projects.seed.ts</c>).
/// </summary>
internal static class DemoLinks
{
    /// <summary>(component code, operation sequence, raw material inputs, consumables) as (card code, quantity).</summary>
    public static readonly (string Node, int Sequence, (string Code, decimal Quantity)[] Raw, (string Code, decimal Quantity)[] Consumables)[] Operations =
    [
        ("ATL-1.1.1", 10, [("PRF-80", 2.4m)], [("CUT-115", 0.1m)]),
        ("ATL-1.1.1", 20, [], [("FLAP-125", 0.2m)]),
        ("ATL-1.1.2", 10, [("ST37-10", 3.2m)], []),
        ("ATL-1.1", 10, [], [("WIRE-08", 0.6m), ("GAS-MIX", 40)]),
        ("ATL-1.1", 20, [], [("SAND-80", 4), ("FLAP-125", 1)]),
        ("ATL-1.2", 10, [("ST37-3", 8)], []),
        ("ATL-2.1", 10, [("SS304-2", 46)], []),
        ("ATL-2.1", 30, [], [("GAS-MIX", 120)]),
        ("ATL-2.1", 40, [], [("SAND-80", 6)]),
        ("ATL-2.2.2", 10, [("AL6061", 4)], []),
        ("ATL-3.5", 10, [("CBL-2.5", 60)], []),
        ("HP-1.1", 10, [("ST37-10", 180)], []),
        ("HP-1.2", 20, [], [("WIRE-08", 1.2m), ("GAS-MIX", 80)]),
    ];

    /// <summary>(component code, card code, quantity per unit of the component).</summary>
    public static readonly (string Node, string Material, decimal Quantity)[] NodeMaterials =
    [
        ("ATL-1.1.1", "PRF-80", 2.4m),
        ("ATL-1.1.2", "ST37-10", 3.2m),
        ("ATL-1.2", "ST37-3", 8),
        ("ATL-2.1", "SS304-2", 46),
        ("ATL-2.2.2", "AL6061", 4),
        ("ATL-3.5", "CBL-2.5", 60),
        ("HP-1.1", "ST37-10", 180),
        ("HP-1.2", "ST37-10", 220),
        ("HP-1.3.1", "ST37-10", 140),
        ("HP-1.3.2", "C45-50", 6),
        ("HP-2.1", "C45-50", 38),
        ("HP-3.3", "ST37-3", 35),
        ("HP-3.4", "HOSE-12", 8),
        ("CV-1.1", "AL6061", 12),
        ("CV-1.2", "PRF-40", 1.2m),
        ("CV-2.1", "C45-50", 22),
    ];

    /// <summary>
    /// Requisitions: (number, department key, requester, project key, request day, due day, warehouse index, status, notes, lines).
    /// Days are relative to today; the warehouse index is the seed order of <see cref="DemoInventory.Warehouses"/> (1 = main).
    /// </summary>
    public static readonly (string Number, string Department, string Requester, string Project, int Requested, int Due, int Warehouse,
        RequisitionStatus Status, string Notes, (string Code, decimal Quantity, string Note)[] Lines)[] Requisitions =
    [
        ("MR-2026-005", "3", "خالد الشامي", "1", -1, 2, 3, RequisitionStatus.New, "لخط لحام الإطارات",
            [("WIRE-08", 20, ""), ("FLAP-125", 15, "حبيبات 60 إن توفرت"), ("CUT-115", 30, "")]),
        ("MR-2026-006", "1", "أحمد الخطيب", "2", -2, 1, 2, RequisitionStatus.Preparing, "",
            [("ST37-3", 200, "ألواح كاملة بدون قص"), ("ST37-10", 300, "")]),
        ("MR-2026-007", "5", "عمر السيد", "1", -5, -1, 1, RequisitionStatus.Ready, "مطلوب قبل بدء التجميع",
            [("PRF-40", 40, ""), ("PAINT-01", 10, "")]),
        ("MR-2026-004", "4", "رامي حداد", "2", -7, -4, 2, RequisitionStatus.Delivered, "",
            [("C45-50", 85, "")]),
    ];
}
