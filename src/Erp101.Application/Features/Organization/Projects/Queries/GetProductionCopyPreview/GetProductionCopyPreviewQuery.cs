using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProductionCopyPreview;

/// <summary>Spec 19: a dry run of sending a template to production. <paramref name="Code"/> is the copy's project code, when typed already.</summary>
public sealed record GetProductionCopyPreviewQuery(Guid Id, string? Code) : IQuery<ProductionCopyPreviewResponse>;
