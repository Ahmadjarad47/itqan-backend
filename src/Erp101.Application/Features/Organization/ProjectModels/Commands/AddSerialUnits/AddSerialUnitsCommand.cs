using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.AddSerialUnits;

/// <summary>P8: 1 to 50 units numbered after the highest existing one. <paramref name="ExpectedVersion"/> is the model's ETag.</summary>
public sealed record AddSerialUnitsCommand(Guid ModelId, int Count, uint ExpectedVersion) : ICommand<ProjectModelResponse>;
