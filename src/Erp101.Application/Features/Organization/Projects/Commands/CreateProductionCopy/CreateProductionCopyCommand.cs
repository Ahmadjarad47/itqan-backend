using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Organization.Projects.Commands.CreateProductionCopy;

/// <summary>Spec 19: sends a template to production as an independent copy under the typed code (its prefix replaces the template's).</summary>
public sealed record CreateProductionCopyCommand(Guid SourceId, string Code, string Name, int ProductionQuantity, DateOnly DueDate)
    : ICommand<ProductionCopyResponse>;
