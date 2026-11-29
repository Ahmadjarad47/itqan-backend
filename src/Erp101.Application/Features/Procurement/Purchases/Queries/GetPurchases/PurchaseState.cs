namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;

/// <summary>Where a request is in its flow, for the list filter. Sent as kebab-case text.</summary>
public enum PurchaseState
{
    /// <summary>Not yet received into the warehouse.</summary>
    Open = 0,

    /// <summary>Received into the warehouse.</summary>
    Completed = 1,

    /// <summary>The PO is created and the goods have not arrived.</summary>
    Incoming = 2,

    /// <summary>The RFQ went out and the options are not presented yet.</summary>
    AwaitingQuotes = 3,

    /// <summary>Delivered, not yet received into the warehouse.</summary>
    AwaitingReceipt = 4,

    /// <summary>The ETA passed and the goods have not arrived.</summary>
    Delayed = 5,

    /// <summary>Not received and past the ETA, counted to the delivery date once the goods arrived.</summary>
    Late = 6,
}
