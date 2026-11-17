using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>
/// A product made for a customer, in a quantity, by a due date. The product tree (part 03) hangs from it:
/// <see cref="ProjectCreated"/> lets that part create the level 0 node without this one knowing about it.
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

    /// <summary>New projects start in <see cref="ProjectStatus.Planning"/>.</summary>
    public static Project Create(string code, string name, string customer, Guid? programId, int productionQuantity, DateOnly dueDate, Guid? id = null)
    {
        var project = id is { } fixedId ? new Project(fixedId) : new Project();
        project.Code = code.Trim();
        project.Update(name, customer, programId, productionQuantity, dueDate, ProjectStatus.Planning);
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

    /// <summary>P6: only a project still in planning may be deleted.</summary>
    public Result EnsureDeletable() =>
        Status == ProjectStatus.Planning ? Result.Success() : ProjectErrors.NotDeletable;
}
