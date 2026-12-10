namespace Erp101.Api.Endpoints.Files.Attachments.SaveOfficeCallback;

/// <summary>The callback body of OnlyOffice; only its signed <c>token</c> is read (the other fields are not trusted).</summary>
public sealed record SaveOfficeCallbackRequest(string? Token);
