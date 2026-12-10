namespace Erp101.Application.Abstractions.Office;

/// <summary>The signed part of an OnlyOffice save callback: its status (2 and 6 carry an edited file) and where the edited file is.</summary>
public sealed record OfficeCallbackPayload(int Status, string? Url);
