using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.RemoveSerialUnit;

/// <summary>Its number is not reused (P8). <paramref name="ExpectedVersion"/> is the model's ETag.</summary>
public sealed record RemoveSerialUnitCommand(Guid ModelId, Guid UnitId, uint ExpectedVersion) : ICommand<ProjectModelResponse>;
