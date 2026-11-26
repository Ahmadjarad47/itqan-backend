namespace Erp101.Domain.Procurement;

/// <summary>The 10 fixed stages of a purchase, in order (spec 06 §2).</summary>
public enum PurchaseStageKey
{
    TechnicalInfo = 0,
    MarketResearch = 1,
    RfqSent = 2,
    OptionsPresented = 3,
    McdmDecision = 4,
    PoCreated = 5,
    LeadTime = 6,
    Delivered = 7,
    QualityControl = 8,
    WarehouseReceipt = 9,
}
