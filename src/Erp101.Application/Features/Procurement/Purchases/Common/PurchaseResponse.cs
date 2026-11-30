using System.Text.Json;
using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>
/// A purchase request with everything under it and its computed values (spec 06 §4). <see cref="CurrentStage"/> is null when all
/// 10 stages are done; <see cref="Status"/> is the Arabic label of what the request is waiting for. <see cref="Version"/> is the ETag
/// and covers the stages, contacts, quotes, awards and the MCDM matrix. SupplierId, UnitPrice,
/// Eta, RevisedEta and QualityResult summarise the awards.
/// </summary>
public sealed record PurchaseResponse(
    Guid Id,
    string Number,
    string Title,
    PurchaseKind Kind,
    Guid? ProjectId,
    string? ProjectCode,
    Guid? NodeId,
    string? NodeCode,
    Guid? MaterialId,
    Guid? WarehouseId,
    decimal Quantity,
    UnitOfMeasure Unit,
    PurchasePriority Priority,
    Guid? SupplierId,
    string? SupplierName,
    decimal? UnitPrice,
    DateOnly? Eta,
    DateOnly? RevisedEta,
    QualityResult? QualityResult,
    string CorrectiveAction,
    PurchaseStageKey? CurrentStage,
    int DoneStages,
    decimal Progress,
    string Status,
    bool Completed,
    int? ResearchDays,
    int EtaDelayDays,
    bool Delayed,
    int OverdueContacts,
    IReadOnlyList<PurchaseStageResponse> Stages,
    IReadOnlyList<PurchaseContactResponse> Contacts,
    IReadOnlyList<PurchaseQuoteResponse> Quotes,
    PurchaseMcdmResponse Mcdm,
    DateTimeOffset CreatedAt,
    uint Version,
    IReadOnlyDictionary<string, JsonElement> CustomFields,
    IReadOnlyList<PurchaseAwardResponse> Awards,
    decimal UncoveredQuantity,
    IReadOnlyList<EtaRevisionResponse> EtaRevisions,
    PurchaseComponentResponse? Component,
    string CompanyName);
