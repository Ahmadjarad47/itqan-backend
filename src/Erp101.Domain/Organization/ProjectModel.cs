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

    /// <summary>
    /// Spec 13, C15: the same configuration, as a key (a hash of the frozen tree). Null for models made by hand before then, or without a
    /// configuration. Unique within the project, so one configuration is one model.
    /// </summary>
    public string? ConfigurationKey { get; private set; }

    private readonly List<ModelConfigurationItem> _items = [];

    /// <summary>Spec 13, C13: the product tree as it was when the configuration was made.</summary>
    public IReadOnlyCollection<ModelConfigurationItem> Items => _items.AsReadOnly();

    /// <summary>Spec 13, C13: stores the frozen tree. Done once, when the model is made from a configuration.</summary>
    public void Freeze(string key, IEnumerable<ModelConfigurationItem> items)
    {
        ConfigurationKey = key;
        _items.Clear();
        _items.AddRange(items);
    }

    /// <summary>
    /// P8 and spec 13, C15: 1 to 50 units numbered after the highest number of the whole project (<paramref name="highestInProject"/>), so
    /// <c>A104_1</c>, <c>A104_2</c>… run across all the project's models and are never reused.
    /// </summary>
    public Result<IReadOnlyList<SerialUnit>> AddUnits(
        int count, string projectCode, int highestInProject, SerialUnitStatus status = SerialUnitStatus.Planned, Guid? productionOrderId = null)
    {
        if (count is < 1 or > MaxUnitsPerBatch)
        {
            return ProjectModelErrors.InvalidUnitCount;
        }

        var added = Enumerable.Range(highestInProject + 1, count)
            .Select(n => new SerialUnit(Id, $"{projectCode}_{n}", n, status, productionOrderId))
            .ToList();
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
