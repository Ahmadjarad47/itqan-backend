namespace Erp101.Application.Features.Production.Workstations.Common;

/// <summary><paramref name="InForce"/>: this is the price of today. A price still ahead can be removed (L3).</summary>
public sealed record WorkstationRateResponse(Guid Id, decimal Rate, DateOnly EffectiveFrom, bool InForce);
