using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.UpdateSerialUnit;

/// <summary>P11: any status. <paramref name="ExpectedVersion"/> is the model's ETag (the unit is part of the model).</summary>
public sealed record UpdateSerialUnitCommand(Guid ModelId, Guid UnitId, SerialUnitStatus Status, string Note, uint ExpectedVersion)
    : ICommand<ProjectModelResponse>;
