using Erp101.Domain.Production;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// One demo operation (<c>production.seed.ts</c>). <see cref="Start"/> is days from today and <see cref="Days"/> its length.
/// <see cref="State"/>: done, late, active or planned. <see cref="External"/> is (subcontractor, unit cost) and
/// <see cref="Company"/> (department key, hourly rate). <see cref="Components"/> are (component code, quantity) inputs.
/// </summary>
internal sealed record DemoOperation(
    string Name,
    string? Ws,
    decimal Hours,
    int Start,
    int Days,
    string State = "planned",
    decimal Setup = 0,
    decimal Run = 0,
    decimal Progress = 0,
    (string Name, decimal UnitCost)? External = null,
    (string DepartmentKey, decimal Rate)? Company = null,
    (string Code, decimal Quantity)[]? Components = null,
    string Description = "",
    string? Delay = null,
    QcStatus? Qc = null);
