namespace Erp101.Domain.People;

/// <summary>
/// The 20 permissions of the system, identical to the front end's <c>rbac.ts</c> (format <c>&lt;module&gt;.&lt;action&gt;</c>).
/// They are code, not data: every endpoint names the one it needs. Adding one here gives it to the
/// administrator role automatically (<see cref="Role.EffectivePermissions"/>).
/// </summary>
public static class Permissions
{
    public const string DashboardView = "dashboard.view";
    public const string ProjectsView = "projects.view";
    public const string ProjectsManage = "projects.manage";
    public const string BomEdit = "bom.edit";
    public const string BomDecide = "bom.decide";
    public const string CostingView = "costing.view";
    public const string CostingSimulate = "costing.simulate";
    public const string ProcurementView = "procurement.view";
    public const string ProcurementManage = "procurement.manage";
    public const string SuppliersManage = "suppliers.manage";
    public const string InventoryView = "inventory.view";
    public const string InventoryManage = "inventory.manage";
    public const string WarehousesManage = "warehouses.manage";
    public const string ProductionView = "production.view";
    public const string RoutingEdit = "routing.edit";
    public const string TasksManage = "tasks.manage";
    public const string TasksOwn = "tasks.own";
    public const string AdminRoles = "admin.roles";
    public const string AdminUsers = "admin.users";
    public const string AdminFields = "admin.fields";
    public const string AdminAudit = "admin.audit";

    public static readonly IReadOnlyList<PermissionGroup> Groups =
    [
        new("لوحة القيادة", "dashboard",
        [
            new(DashboardView, "عرض لوحة القيادة", "المؤشرات العامة وتقدم المشاريع"),
        ]),
        new("المشاريع وشجرة المنتج", "tree",
        [
            new(ProjectsView, "عرض المشاريع والشجرة", "تصفح المستويات وتفاصيل المكونات"),
            new(ProjectsManage, "إدارة المشاريع", "إنشاء المشاريع وتعديل كمية الإنتاج"),
            new(BomEdit, "تحرير شجرة المنتج", "إضافة وتعديل وحذف المكونات والملفات والمواد"),
            new(BomDecide, "قرار التصنيع / الشراء", "تحديد MAKE أو BUY للمكونات"),
        ]),
        new("التكلفة التراكمية", "coins",
        [
            new(CostingView, "عرض تقارير التكلفة", "التكلفة التراكمية حسب الشجرة"),
            new(CostingSimulate, "تعديل الأسعار ومحاكاتها", "تغيير أسعار المواد وأسعار الشراء"),
        ]),
        new("الشراء والموردون", "cart",
        [
            new(ProcurementView, "عرض طلبات الشراء", "القوائم وحالة كل طلب"),
            new(ProcurementManage, "إدارة تدفق الشراء", "المراحل، عروض الأسعار، MCDM، الشراء المستقل"),
            new(SuppliersManage, "إدارة الموردين", "إضافة وتعديل وحذف الموردين"),
        ]),
        new("إدارة المستودعات", "warehouse",
        [
            new(InventoryView, "عرض المستودعات والمخزون", "لوحة المستودعات، البطاقات، الحركات والتقارير"),
            new(InventoryManage, "حركات المخزون وبطاقات المنتجات", "إنشاء البطاقات، الوارد والصادر، المناقلة والإتلاف، طلبات الاحتياج والتوريد"),
            new(WarehousesManage, "إدارة المستودعات", "إنشاء المستودعات والرفوف وترميزها والقوائم المنسدلة"),
        ]),
        new("الإنتاج", "factory",
        [
            new(ProductionView, "عرض الإنتاج وجانت", "حوض التصنيع والمسارات ومخطط جانت"),
            new(RoutingEdit, "تحرير مسارات الإنتاج", "العمليات، التقدم، الجودة"),
        ]),
        new("تتبع المهام", "clipboard",
        [
            new(TasksManage, "إدارة المهام (شاشة المدير)", "إنشاء وإسناد وأرشفة المهام"),
            new(TasksOwn, "مهامي (شاشة الموظف)", "استلام وتنفيذ المهام الشخصية"),
        ]),
        new("إدارة النظام", "shield",
        [
            new(AdminRoles, "إدارة الأدوار والصلاحيات", "إنشاء الأدوار وتحديد صلاحياتها"),
            new(AdminUsers, "إدارة المستخدمين", "إضافة المستخدمين وإسناد الأدوار"),
            new(AdminFields, "الحقول المخصصة", "تعريف حقول ديناميكية للكيانات"),
            new(AdminAudit, "سجل العمليات", "عرض كل إضافة وتعديل وحذف ومن قام به"),
        ]),
    ];

    /// <summary>Every permission, in catalog order.</summary>
    public static readonly IReadOnlyList<string> All = [.. Groups.SelectMany(g => g.Permissions.Select(p => p.Key))];

    private static readonly HashSet<string> Known = [.. All];

    public static bool IsKnown(string permission) => Known.Contains(permission);

    /// <summary>True when every permission in <paramref name="wanted"/> is also in <paramref name="held"/> (R12).</summary>
    public static bool Covers(IEnumerable<string> held, IEnumerable<string> wanted) =>
        !wanted.Except(held, StringComparer.Ordinal).Any();
}
