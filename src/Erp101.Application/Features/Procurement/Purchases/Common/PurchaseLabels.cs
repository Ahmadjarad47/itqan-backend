using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>Arabic names of the 10 stages and the status line of a request.</summary>
internal static class PurchaseLabels
{
    private static readonly Dictionary<PurchaseStageKey, string> Stages = new()
    {
        [PurchaseStageKey.TechnicalInfo] = "مشاركة المعلومات الفنية",
        [PurchaseStageKey.MarketResearch] = "مرحلة البحث",
        [PurchaseStageKey.RfqSent] = "طلب عروض الأسعار (RFQ)",
        [PurchaseStageKey.OptionsPresented] = "تقديم الخيارات",
        [PurchaseStageKey.McdmDecision] = "قرار متعدد المعايير (MCDM)",
        [PurchaseStageKey.PoCreated] = "فتح أمر الشراء (PO)",
        [PurchaseStageKey.LeadTime] = "وقت التسليم المقدر (ETA)",
        [PurchaseStageKey.Delivered] = "التسليم / قبول المستودع",
        [PurchaseStageKey.QualityControl] = "مراقبة الجودة",
        [PurchaseStageKey.WarehouseReceipt] = "الاستلام في المستودع",
    };

    public static string Stage(PurchaseStageKey key) => Stages[key];

    public static string Status(PurchaseRequest request)
    {
        if (request.CurrentStageIndex >= PurchaseRequest.StageCount)
        {
            return "مكتمل ومستلم";
        }

        var current = (PurchaseStageKey)request.CurrentStageIndex;
        return current == PurchaseStageKey.WarehouseReceipt && request.QualityResult == QualityResult.Failed
            ? "مرفوض بالجودة"
            : Stage(current);
    }
}
