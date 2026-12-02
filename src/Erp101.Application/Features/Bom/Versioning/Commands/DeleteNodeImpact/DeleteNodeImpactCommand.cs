using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Bom.Versioning.Commands.DeleteNodeImpact;

/// <summary>Spec 13: removes a relation with its compatibility pairs. The versions stay.</summary>
public sealed record DeleteNodeImpactCommand(Guid Id, uint ExpectedVersion) : ICommand;
