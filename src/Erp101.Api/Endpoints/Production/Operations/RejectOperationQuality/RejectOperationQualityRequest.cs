namespace Erp101.Api.Endpoints.Production.Operations.RejectOperationQuality;

/// <summary><see cref="ReworkSequence"/>: the operation of the same route the work goes back to.</summary>
public sealed record RejectOperationQualityRequest(int ReworkSequence, string Note);
