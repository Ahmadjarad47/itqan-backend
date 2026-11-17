using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>
/// A variant of a project's product (e.g. ATL-200.2 "eight nozzles with automatic capper"), with its serial units.
/// Aggregate root of its units: every unit change goes through here and bumps <see cref="UnitsRevision"/>,
/// so the model's version (ETag) changes too and two people can't overwrite each other's unit edits.
/// </summary>
public sealed class ProjectModel : AuditableEntity
{
    public const int CodeMaxLength = 40;
    public const int NameMaxLength = 150;
    public const int DescriptionMaxLength = 500;
    public const int MaxUnitsPerBatch = 50;

    private readonly List<SerialUnit> _units = [];

    private ProjectModel() { }

    private ProjectModel(Guid id) : base(id) { }

    public Guid ProjectId { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    /// <summary>Incremented by every unit change, so the model row (and its ETag) changes with its units.</summary>
    public int UnitsRevision { get; private set; }

    public IReadOnlyCollection<SerialUnit> Units => _units.AsReadOnly();

    /// <summary><paramref name="id"/> is only given by the seed, to keep it idempotent.</summary>
    public static ProjectModel Create(Guid projectId, string code, string name, string description, Guid? id = null)
    {
        var model = id is { } fixedId ? new ProjectModel(fixedId) : new ProjectModel();
        model.ProjectId = projectId;
        model.Update(code, name, description);
        return model;
    }

    /// <summary>P7: the code suggested when none is given, e.g. ATL-200 with 2 models → ATL-200.3.</summary>
    public static string SuggestCode(string projectCode, int existingModels) => $"{projectCode}.{existingModels + 1}";

    /// <summary>Existing serials keep their prefix (P9).</summary>
    public void Update(string code, string name, string description)
    {
        Code = code.Trim();
        Name = name.Trim();
        Description = description.Trim();
    }

    /// <summary>P8: 1 to 50 units, numbered after the highest existing number (gaps are not reused).</summary>
    public Result<IReadOnlyList<SerialUnit>> AddUnits(int count)
    {
        if (count is < 1 or > MaxUnitsPerBatch)
        {
            return ProjectModelErrors.InvalidUnitCount;
        }

        var highest = _units.Count == 0 ? 0 : _units.Max(u => u.Number);
        var added = Enumerable.Range(highest + 1, count).Select(n => new SerialUnit(Id, Code, n)).ToList();
        _units.AddRange(added);
        UnitsRevision++;
        return added;
    }

    public Result UpdateUnit(Guid unitId, SerialUnitStatus status, string note)
    {
        var unit = _units.Find(u => u.Id == unitId);
        if (unit is null)
        {
            return ProjectModelErrors.UnitNotFound;
        }

        unit.Update(status, note);
        UnitsRevision++;
        return Result.Success();
    }

    public Result RemoveUnit(Guid unitId)
    {
        var unit = _units.Find(u => u.Id == unitId);
        if (unit is null)
        {
            return ProjectModelErrors.UnitNotFound;
        }

        _units.Remove(unit);
        UnitsRevision++;
        return Result.Success();
    }
}
