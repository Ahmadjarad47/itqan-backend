using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Organization.ProjectModels.Queries.GetSerialUnitItems;

/// <summary>One part of a unit with its code in that unit (spec 13, C16): <c>ATL144_v2_3</c> is the camera version 2 of unit number 3.</summary>
public sealed record SerialUnitPartResponse(
    string Code, string Name, decimal Quantity, UnitOfMeasure Unit, int? VersionNumber, string PartCode);
