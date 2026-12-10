namespace Erp101.Api.Endpoints.Organization.Projects.CreateProductionCopy;

public sealed record CreateProductionCopyRequest(string Code, string Name, int ProductionQuantity, DateOnly DueDate);
