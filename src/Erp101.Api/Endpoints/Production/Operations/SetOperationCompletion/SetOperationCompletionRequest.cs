namespace Erp101.Api.Endpoints.Production.Operations.SetOperationCompletion;

/// <summary>Without <see cref="ActualFinish"/> the existing finish date, or today, is used.</summary>
public sealed record SetOperationCompletionRequest(bool Completed, DateOnly? ActualFinish = null);
