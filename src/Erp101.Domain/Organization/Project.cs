using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>
/// A product made for a customer, in a quantity, by a due date. Its product tree (part 03) is created with it,
/// in the same save, by the create handler (spec 03, B1).
/// </summary>
public sealed class Project : AuditableEntity
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 150;
    public const int CustomerMaxLength = 150;

    private Project() { }

    private Project(Guid id) : base(id) { }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string Customer { get; private set; } = string.Empty;

    /// <summary>Null when the project is not grouped under a program (P5).</summary>
    public Guid? ProgramId { get; private set; }

    /// <summary>End-product units to produce, at least 1 (P3).</summary>
    public int ProductionQuantity { get; private set; }

    public DateOnly DueDate { get; private set; }

    public ProjectStatus Status { get; private set; }

    /// <summary>Spec 19, T1: new projects are templates; the kind never changes.</summary>
    public ProjectKind Kind { get; private set; } = ProjectKind.Template;

    /// <summary>Spec 19: the template a production copy was taken from. Null on templates, and after that template is deleted (T6).</summary>
    public Guid? SourceProjectId { get; private set; }

    /// <summary>Spec 19, T2: 1, 2, ... per template; set only on production copies.</summary>
    public int? CopyNumber { get; private set; }

    public bool IsTemplate => Kind == ProjectKind.Template;

    /// <summary>New projects start in <see cref="ProjectStatus.Planning"/>.</summary>
    public static Project Create(string code, string name, string customer, Guid? programId, int productionQuantity, DateOnly dueDate, Guid? id = null)
    {
        var project = id is { } fixedId ? new Project(fixedId) : new Project();
        project.Code = code.Trim();
        project.Update(name, customer, programId, productionQuantity, dueDate, ProjectStatus.Planning);
        project.RaiseDomainEvent(new ProjectCreated(project.Id));
        return project;
    }

    /// <summary>
    /// Spec 19, T4, T7: the production copy of <paramref name="source"/>, active from the start. Customer and program come from the
    /// template; the name, quantity and due date are the ones typed. The caller has checked that the source is a template (T2).
    /// </summary>
    public static Project CreateProductionCopy(
        Project source, string code, string name, int productionQuantity, DateOnly dueDate, int copyNumber, Guid? id = null)
    {
        var project = id is { } fixedId ? new Project(fixedId) : new Project();
        project.Code = code.Trim();
        project.Update(name, source.Customer, source.ProgramId, productionQuantity, dueDate, ProjectStatus.Active);
        project.Kind = ProjectKind.Production;
        project.SourceProjectId = source.Id;
        project.CopyNumber = copyNumber;
        project.RaiseDomainEvent(new ProjectCreated(project.Id));
        return project;
    }

    /// <summary>The code is fixed once created: other parts (BOM codes, serials) derive from it.</summary>
    public void Update(string name, string customer, Guid? programId, int productionQuantity, DateOnly dueDate, ProjectStatus status)
    {
        if (productionQuantity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(productionQuantity), "Production quantity must be at least 1.");
        }

        Name = name.Trim();
        Customer = customer.Trim();
        ProgramId = programId;
        ProductionQuantity = productionQuantity;
        DueDate = dueDate;
        Status = status;
    }

    /// <summary>Spec 19, T6: the template was deleted; the copy forgets where it came from but keeps its copy number.</summary>
    public void ClearSource() => SourceProjectId = null;

    /// <summary>P6: only a project still in planning may be deleted.</summary>
    public Result EnsureDeletable() =>
        Status == ProjectStatus.Planning ? Result.Success() : ProjectErrors.NotDeletable;
}
